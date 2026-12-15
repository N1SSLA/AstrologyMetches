using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Matching.Tests;

public class MatchTests
{
    private readonly Guid _userA = Guid.NewGuid();
    private readonly Guid _userB = Guid.NewGuid();

    [Fact]
    public void Constructor_NewMatch_IsActive()
    {
        var match = new Match(_userA, _userB, DateTime.UtcNow);

        Assert.True(match.IsActive);
        Assert.Null(match.UnmatchedBy);
    }

    [Fact]
    public void Unmatch_Participant_BecomesUnmatchedAndRemembersWho()
    {
        var match = new Match(_userA, _userB, DateTime.UtcNow);

        match.Unmatch(_userB);

        Assert.Equal(MatchStatus.Unmatched, match.Status);
        Assert.Equal(_userB, match.UnmatchedBy);
    }

    [Fact]
    public void Unmatch_NotParticipant_ThrowsForbiddenException()
    {
        var match = new Match(_userA, _userB, DateTime.UtcNow);

        Assert.Throws<ForbiddenException>(() => match.Unmatch(Guid.NewGuid()));
    }

    [Fact]
    public void Unmatch_Twice_ThrowsValidationException()
    {
        var match = new Match(_userA, _userB, DateTime.UtcNow);
        match.Unmatch(_userA);

        Assert.Throws<ValidationException>(() => match.Unmatch(_userB));
    }
}
