using AstrologyMatches.Astrology.Application;
using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Matching.Application.Dtos;
using AstrologyMatches.Matching.Application.Services;
using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AstrologyMatches.Matching.Application.Services;

public class MatchingService : IMatchingService
{
    private const int CandidatePoolLimit = 500;

    private readonly IMatchingDbContext _dbContext;
    private readonly IProfilesModuleApi _profilesModuleApi;
    private readonly IAstrologyModuleApi _astrologyModuleApi;
    private readonly INotificationsModuleApi _notificationsApi;
    private readonly ILogger<MatchingService> _logger;

    public MatchingService(
        IMatchingDbContext dbContext,
        IProfilesModuleApi profilesModuleApi,
        IAstrologyModuleApi astrologyModuleApi,
        INotificationsModuleApi notificationsApi,
        ILogger<MatchingService> logger)
    {
        _dbContext = dbContext;
        _profilesModuleApi = profilesModuleApi;
        _astrologyModuleApi = astrologyModuleApi;
        _notificationsApi = notificationsApi;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CandidateDto>> GetCandidatesAsync(
        Guid userId,
        CandidateFilterRequest filter,
        CancellationToken cancellationToken)
    {
        ValidateFilter(filter);

        bool hasProfile = await _profilesModuleApi.UserHasProfileAsync(userId, cancellationToken);
        if (!hasProfile)
        {
            throw new ValidationException("Сначала заполните профиль и данные рождения.");
        }

        List<Guid> swipedIds = await _dbContext.Swipes
            .Where(swipe => swipe.FromUserId == userId)
            .Select(swipe => swipe.ToUserId)
            .ToListAsync(cancellationToken);

        List<Guid> matchedIds = await _dbContext.Matches
            .Where(match => match.UserAId == userId || match.UserBId == userId)
            .Select(match => match.UserAId == userId ? match.UserBId : match.UserAId)
            .ToListAsync(cancellationToken);

        List<Guid> excludedIds = swipedIds
            .Concat(matchedIds)
            .Distinct()
            .ToList();

        IReadOnlyList<CandidateCardContract> poolCards = await _profilesModuleApi.GetCandidateCardsAsync(
            userId,
            excludedIds,
            CandidatePoolLimit,
            cancellationToken);

        List<Guid> selectedIds = ApplyFilters(poolCards, filter)
            .Skip(filter.Offset)
            .Take(filter.Limit)
            .Select(card => card.UserId)
            .ToList();
        if (selectedIds.Count == 0)
        {
            return Array.Empty<CandidateDto>();
        }

        // Фото и presigned URL запрашиваем только для выбранной порции, а не для всего пула
        IReadOnlyList<CandidateCardContract> cards = await _profilesModuleApi.GetCandidateCardsAsync(
            selectedIds,
            cancellationToken);

        IReadOnlyDictionary<Guid, SavedCompatibilityContract> savedCompatibilities =
            await _astrologyModuleApi.GetSavedCompatibilitiesAsync(
                userId,
                cards.Select(card => card.UserId).ToList(),
                cancellationToken);

        var candidates = new List<CandidateDto>();
        foreach (CandidateCardContract card in cards)
        {
            int matchPercent;
            string scoreDescription;
            IReadOnlyList<CompatibilityAspectContract> aspects;

            if (savedCompatibilities.TryGetValue(card.UserId, out SavedCompatibilityContract? saved))
            {
                matchPercent = saved.MatchPercent;
                scoreDescription = saved.Description;
                aspects = saved.Aspects;
            }
            else
            {
                CompatibilityContract compatibility = await _astrologyModuleApi.GetCompatibilityAsync(
                    userId,
                    card.UserId,
                    cancellationToken);
                matchPercent = compatibility.MatchPercent;
                scoreDescription = compatibility.ScoreDescription;
                aspects = compatibility.Aspects;
            }

            candidates.Add(new CandidateDto
            {
                UserId = card.UserId,
                ProfileId = card.ProfileId,
                Name = card.Name,
                Age = card.Age,
                City = card.City,
                ZodiacSign = card.DateOfBirth == null
                    ? string.Empty
                    : ZodiacSignHelper.GetRussianName(ZodiacSignHelper.GetSign(card.DateOfBirth.Value)),
                MainPhotoUrl = card.MainPhotoUrl,
                PhotoUrls = card.PhotoUrls,
                MatchPercent = matchPercent,
                ScoreDescription = scoreDescription,
                Aspects = aspects.Select(ToAspectDto).ToList()
            });
        }

        return candidates
            .OrderByDescending(candidate => candidate.MatchPercent)
            .ThenBy(candidate => candidate.Name)
            .ToList();
    }

    public async Task<SwipeResultDto> SwipeAsync(
        Guid userId,
        CreateSwipeRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TargetUserId == userId)
        {
            throw new ValidationException("Нельзя свайпнуть собственную анкету.");
        }

        SwipeDecision decision = ParseDecision(request.Decision);

        bool hasProfile = await _profilesModuleApi.UserHasProfileAsync(userId, cancellationToken);
        if (!hasProfile)
        {
            throw new ValidationException("Сначала заполните профиль и данные рождения.");
        }

        BirthDataContract? targetBirthData = await _profilesModuleApi.GetBirthDataAsync(
            request.TargetUserId,
            cancellationToken);
        if (targetBirthData == null)
        {
            throw new NotFoundException("Кандидат не найден.");
        }

        BirthDataContract? actorBirthData = await _profilesModuleApi.GetBirthDataAsync(
            userId,
            cancellationToken);

        DateTime now = DateTime.UtcNow;
        Swipe? swipe = await _dbContext.Swipes.FirstOrDefaultAsync(
            item => item.FromUserId == userId && item.ToUserId == request.TargetUserId,
            cancellationToken);
        bool wasAlreadyLiked = swipe?.Decision == SwipeDecision.Like;

        if (swipe == null)
        {
            swipe = new Swipe(userId, request.TargetUserId, decision, now);
            _dbContext.Swipes.Add(swipe);
        }
        else
        {
            swipe.Update(decision, now);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (decision != SwipeDecision.Like)
        {
            return new SwipeResultDto { IsMatch = false };
        }

        bool hasReciprocalLike = await _dbContext.Swipes.AnyAsync(
            item => item.FromUserId == request.TargetUserId
                && item.ToUserId == userId
                && item.Decision == SwipeDecision.Like,
            cancellationToken);

        if (!hasReciprocalLike)
        {
            if (!wasAlreadyLiked)
            {
                string actorName = actorBirthData?.Name ?? "Пользователь";
                await TryNotifyAsync(
                    request.TargetUserId,
                    NotificationKind.NewLike,
                    "Новая симпатия",
                    actorName + " лайкнул(а) вашу анкету.",
                    userId,
                    matchId: null,
                    cancellationToken);
            }

            return new SwipeResultDto { IsMatch = false };
        }

        (Guid firstId, Guid secondId) = OrderIds(userId, request.TargetUserId);
        Match? match = await _dbContext.Matches.FirstOrDefaultAsync(
            item => item.UserAId == firstId && item.UserBId == secondId,
            cancellationToken);

        if (match != null && !match.IsActive)
        {
            // После размэтча пара не сматчивается снова, даже если оба опять лайкнули друг друга
            return new SwipeResultDto { IsMatch = false };
        }

        bool isNewMatch = match == null;
        if (isNewMatch)
        {
            match = new Match(firstId, secondId, now);
            _dbContext.Matches.Add(match);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Создан мэтч {MatchId} для пользователей {UserAId} и {UserBId}",
            match!.Id, firstId, secondId);

        if (isNewMatch)
        {
            string actorName = actorBirthData?.Name ?? "Пользователь";
            await TryNotifyAsync(
                request.TargetUserId,
                NotificationKind.NewMatch,
                "Новый мэтч",
                "У вас взаимная симпатия с " + actorName + ".",
                userId,
                match.Id,
                cancellationToken);

            await TryNotifyAsync(
                userId,
                NotificationKind.NewMatch,
                "Новый мэтч",
                "У вас взаимная симпатия с " + targetBirthData.Name + ".",
                request.TargetUserId,
                match.Id,
                cancellationToken);
        }

        MatchDto matchDto = await BuildMatchDtoAsync(match, userId, cancellationToken);
        return new SwipeResultDto
        {
            IsMatch = true,
            Match = matchDto
        };
    }

    public async Task<IReadOnlyList<MatchDto>> GetMatchesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        List<Match> matches = await _dbContext.Matches
            .Where(match => (match.UserAId == userId || match.UserBId == userId)
                && match.Status == MatchStatus.Active)
            .OrderByDescending(match => match.CreatedAt)
            .ToListAsync(cancellationToken);

        if (matches.Count == 0)
        {
            return Array.Empty<MatchDto>();
        }

        List<Guid> otherUserIds = matches
            .Select(match => OtherUserId(match, userId))
            .Distinct()
            .ToList();

        IReadOnlyList<CandidateCardContract> cards = await _profilesModuleApi.GetCandidateCardsAsync(
            otherUserIds,
            cancellationToken);
        Dictionary<Guid, CandidateCardContract> cardsByUserId = cards.ToDictionary(card => card.UserId);

        // Совместимость уже посчитана в момент мэтча, поэтому берём сохранённую одним запросом.
        // Пересчёт через AstroService на каждый запрос списка ронял весь список, если у кого-то нет данных
        // рождения или AstroService недоступен
        IReadOnlyDictionary<Guid, SavedCompatibilityContract> compatibilities =
            await _astrologyModuleApi.GetSavedCompatibilitiesAsync(userId, otherUserIds, cancellationToken);

        var result = new List<MatchDto>();
        foreach (Match match in matches)
        {
            Guid otherUserId = OtherUserId(match, userId);
            cardsByUserId.TryGetValue(otherUserId, out CandidateCardContract? card);
            compatibilities.TryGetValue(otherUserId, out SavedCompatibilityContract? compatibility);

            result.Add(new MatchDto
            {
                MatchId = match.Id,
                UserId = otherUserId,
                ProfileId = card?.ProfileId,
                Name = card?.Name ?? "Пользователь",
                Age = card?.Age,
                City = card?.City,
                MainPhotoUrl = card?.MainPhotoUrl,
                MatchPercent = compatibility?.MatchPercent,
                ScoreDescription = compatibility?.Description ?? string.Empty,
                MatchedAt = match.CreatedAt
            });
        }

        return result;
    }

    public async Task<IReadOnlyList<LikedUserDto>> GetLikedUsersAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        List<Swipe> likes = await _dbContext.Swipes
            .Where(swipe => swipe.FromUserId == userId && swipe.Decision == SwipeDecision.Like)
            .OrderByDescending(swipe => swipe.CreatedAt)
            .ToListAsync(cancellationToken);

        if (likes.Count == 0)
        {
            return Array.Empty<LikedUserDto>();
        }

        List<Guid> likedUserIds = likes
            .Select(swipe => swipe.ToUserId)
            .Distinct()
            .ToList();

        IReadOnlyList<CandidateCardContract> cards = await _profilesModuleApi.GetCandidateCardsAsync(
            likedUserIds,
            cancellationToken);
        Dictionary<Guid, CandidateCardContract> cardsByUserId = cards.ToDictionary(card => card.UserId);

        var result = new List<LikedUserDto>();
        foreach (Swipe like in likes)
        {
            cardsByUserId.TryGetValue(like.ToUserId, out CandidateCardContract? card);
            if (card == null)
            {
                continue;
            }

            result.Add(new LikedUserDto
            {
                UserId = like.ToUserId,
                ProfileId = card.ProfileId,
                Name = card.Name,
                Age = card.Age,
                ZodiacSign = card.DateOfBirth == null
                    ? string.Empty
                    : ZodiacSignHelper.GetRussianName(ZodiacSignHelper.GetSign(card.DateOfBirth.Value)),
                City = card.City,
                MainPhotoUrl = card.MainPhotoUrl,
                LikedAt = like.CreatedAt
            });
        }

        return result;
    }

    public async Task<LikeStatusDto> GetLikeStatusAsync(
        Guid userId,
        Guid targetUserId,
        CancellationToken cancellationToken)
    {
        bool isLiked = await _dbContext.Swipes.AnyAsync(
            swipe => swipe.FromUserId == userId
                && swipe.ToUserId == targetUserId
                && swipe.Decision == SwipeDecision.Like,
            cancellationToken);

        return new LikeStatusDto
        {
            TargetUserId = targetUserId,
            IsLiked = isLiked
        };
    }

    public async Task UnlikeAsync(Guid userId, Guid targetUserId, CancellationToken cancellationToken)
    {
        Swipe? swipe = await _dbContext.Swipes.FirstOrDefaultAsync(
            item => item.FromUserId == userId
                && item.ToUserId == targetUserId
                && item.Decision == SwipeDecision.Like,
            cancellationToken);

        if (swipe == null)
        {
            return;
        }

        _dbContext.Swipes.Remove(swipe);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Пользователь {UserId} убрал лайк с пользователя {TargetUserId}",
            userId,
            targetUserId);
    }

    public async Task UnmatchAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        // Ищем сразу по участнику: на чужой мэтч отвечаем так же, как на несуществующий
        Match? match = await _dbContext.Matches.FirstOrDefaultAsync(
            item => item.Id == matchId && (item.UserAId == userId || item.UserBId == userId),
            cancellationToken);

        if (match == null)
        {
            throw new NotFoundException("Мэтч не найден.");
        }

        match.Unmatch(userId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Мэтч {MatchId} разорван пользователем {UserId}", match.Id, userId);
    }

    private async Task<MatchDto> BuildMatchDtoAsync(
        Match match,
        Guid userId,
        CancellationToken cancellationToken)
    {
        Guid otherUserId = OtherUserId(match, userId);

        IReadOnlyList<CandidateCardContract> cards = await _profilesModuleApi.GetCandidateCardsAsync(
            new[] { otherUserId },
            cancellationToken);
        CandidateCardContract? card = cards.FirstOrDefault();

        CompatibilityContract compatibility = await _astrologyModuleApi.GetCompatibilityAsync(
            userId,
            otherUserId,
            cancellationToken);

        return new MatchDto
        {
            MatchId = match.Id,
            UserId = otherUserId,
            ProfileId = card?.ProfileId,
            Name = card?.Name ?? "Пользователь",
            Age = card?.Age,
            City = card?.City,
            MainPhotoUrl = card?.MainPhotoUrl,
            MatchPercent = compatibility.MatchPercent,
            ScoreDescription = compatibility.ScoreDescription,
            MatchedAt = match.CreatedAt
        };
    }

    private static void ValidateFilter(CandidateFilterRequest filter)
    {
        if (filter.Offset < 0)
        {
            throw new ValidationException("Смещение не может быть отрицательным.");
        }

        if (filter.Limit < 1 || filter.Limit > 20)
        {
            throw new ValidationException("Размер порции должен быть от 1 до 20.");
        }

        if (filter.MinAge > filter.MaxAge)
        {
            throw new ValidationException("Минимальный возраст не может быть больше максимального.");
        }

        foreach (string zodiacSign in filter.ZodiacSigns)
        {
            if (!string.IsNullOrWhiteSpace(zodiacSign)
                && !Enum.TryParse<ZodiacSign>(zodiacSign.Trim(), ignoreCase: true, out _))
            {
                throw new ValidationException("Неизвестный знак зодиака.");
            }
        }
    }

    private static IEnumerable<CandidateCardContract> ApplyFilters(
        IEnumerable<CandidateCardContract> cards,
        CandidateFilterRequest filter)
    {
        if (filter.MinAge.HasValue)
        {
            cards = cards.Where(card => card.Age >= filter.MinAge.Value);
        }

        if (filter.MaxAge.HasValue)
        {
            cards = cards.Where(card => card.Age <= filter.MaxAge.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Gender))
        {
            cards = cards.Where(card => string.Equals(
                card.Gender,
                filter.Gender.Trim(),
                StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.LookingFor))
        {
            cards = cards.Where(card => string.Equals(
                card.LookingFor,
                filter.LookingFor.Trim(),
                StringComparison.OrdinalIgnoreCase));
        }

        List<string> interests = filter.Interests
            .Where(interest => !string.IsNullOrWhiteSpace(interest))
            .Select(interest => interest.Trim())
            .ToList();
        if (interests.Count > 0)
        {
            cards = cards.Where(card => interests.Any(interest =>
                card.Interests.Contains(interest, StringComparison.OrdinalIgnoreCase)));
        }

        List<ZodiacSign> zodiacSigns = new();
        foreach (string value in filter.ZodiacSigns)
        {
            if (!string.IsNullOrWhiteSpace(value)
                && Enum.TryParse<ZodiacSign>(value.Trim(), ignoreCase: true, out ZodiacSign zodiacSign))
            {
                zodiacSigns.Add(zodiacSign);
            }
        }

        if (zodiacSigns.Count > 0)
        {
            cards = cards.Where(card => card.DateOfBirth.HasValue
                && zodiacSigns.Contains(ZodiacSignHelper.GetSign(card.DateOfBirth.Value)));
        }

        return cards;
    }

    private async Task TryNotifyAsync(
        Guid recipientId,
        NotificationKind kind,
        string title,
        string body,
        Guid? actorId,
        Guid? matchId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _notificationsApi.CreateAsync(
                new CreateNotificationRequest(recipientId, kind, title, body, actorId, matchId),
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Ошибка уведомления не должна отменять сохранённый свайп или мэтч
            _logger.LogWarning(exception, "Не удалось создать уведомление {Kind} для {RecipientId}", kind, recipientId);
        }
    }

    private static SwipeDecision ParseDecision(string decision)
    {
        return decision.Trim().ToLowerInvariant() switch
        {
            "like" => SwipeDecision.Like,
            "pass" => SwipeDecision.Pass,
            _ => throw new ValidationException("Решение должно быть like или pass.")
        };
    }

    private static Guid OtherUserId(Match match, Guid userId)
    {
        return match.UserAId == userId ? match.UserBId : match.UserAId;
    }

    private static (Guid FirstId, Guid SecondId) OrderIds(Guid firstId, Guid secondId)
    {
        return firstId.CompareTo(secondId) <= 0
            ? (firstId, secondId)
            : (secondId, firstId);
    }

    private static CompatibilityAspectDto ToAspectDto(CompatibilityAspectContract aspect)
    {
        return new CompatibilityAspectDto
        {
            Title = aspect.Title,
            Description = aspect.Description,
            IsHarmonious = aspect.IsHarmonious,
            IsPassionSpark = aspect.IsPassionSpark,
            Orb = aspect.Orb
        };
    }
}
