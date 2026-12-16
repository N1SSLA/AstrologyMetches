using AstrologyMatches.Profiles.Application.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace AstrologyMatches.Profiles.Infrastructure.Storage;

public class MinioPhotoStorage : IPhotoStorage
{
    private readonly IMinioClient _minioClient;
    private readonly MinioOptions _options;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public MinioPhotoStorage(
        IMinioClient minioClient,
        IOptions<MinioOptions> options,
        IHttpContextAccessor httpContextAccessor)
    {
        _minioClient = minioClient;
        _options = options.Value;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task UploadAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken)
    {
        await EnsureBucketExistsAsync(cancellationToken);

        var putArgs = new PutObjectArgs()
            .WithBucket(_options.BucketName)
            .WithObject(objectKey)
            .WithStreamData(content)
            .WithObjectSize(content.Length)
            .WithContentType(contentType);

        await _minioClient.PutObjectAsync(putArgs, cancellationToken);
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
    {
        var removeArgs = new RemoveObjectArgs()
            .WithBucket(_options.BucketName)
            .WithObject(objectKey);

        await _minioClient.RemoveObjectAsync(removeArgs, cancellationToken);
    }

    public async Task<string> GetDownloadUrlAsync(string objectKey)
    {
        (string endpoint, bool useSsl) = GetPublicEndpoint();

        // Ссылку подписываем на публичный адрес фронтенда: браузер скачает фото через nginx,
        // поэтому адрес MinIO не обязан быть доступен с другого компьютера.
        IMinioClient publicClient = new MinioClient()
            .WithEndpoint(endpoint)
            .WithCredentials(_options.AccessKey, _options.SecretKey)
            .WithSSL(useSsl)
            .WithRegion(_options.Region)
            .Build();

        var presignedArgs = new PresignedGetObjectArgs()
            .WithBucket(_options.BucketName)
            .WithObject(objectKey)
            .WithExpiry(_options.UrlLifetimeMinutes * 60);

        return await publicClient.PresignedGetObjectAsync(presignedArgs);
    }

    private (string Endpoint, bool UseSsl) GetPublicEndpoint()
    {
        HttpRequest? request = _httpContextAccessor.HttpContext?.Request;
        if (request == null)
        {
            return (_options.Endpoint, _options.UseSsl);
        }

        string forwardedProto = request.Headers["X-Forwarded-Proto"].ToString();
        bool useSsl = request.IsHttps
            || string.Equals(forwardedProto, "https", StringComparison.OrdinalIgnoreCase);

        return (request.Host.Value ?? _options.Endpoint, useSsl);
    }

    // Bucket создаётся при первой загрузке, чтобы на новой машине не настраивать MinIO руками
    private async Task EnsureBucketExistsAsync(CancellationToken cancellationToken)
    {
        bool bucketExists = await _minioClient.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(_options.BucketName), cancellationToken);

        if (!bucketExists)
        {
            await _minioClient.MakeBucketAsync(
                new MakeBucketArgs().WithBucket(_options.BucketName), cancellationToken);
        }
    }
}
