using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Luoli.Common.Storage;

/// <summary>
/// 基于 AWSSDK.S3 的对象存储实现，兼容 MinIO / RustFS 等自托管 S3 服务。
/// </summary>
public class S3ObjectStorage : IObjectStorage
{
    private readonly IAmazonS3 _client;

    public S3ObjectStorage(S3Options options)
    {
        var config = new AmazonS3Config
        {
            ServiceURL = options.Endpoint,
            ForcePathStyle = options.ForcePathStyle,
            UseHttp = !options.UseSsl,
            RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region),
            MaxErrorRetry = 3
        };
        var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretKey);
        _client = new AmazonS3Client(credentials, config);
    }

    public async Task UploadAsync(string bucket, string key, Stream stream, CancellationToken ct = default)
    {
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = stream,
            AutoCloseStream = false
        }, ct);
    }

    public async Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default)
    {
        var response = await _client.GetObjectAsync(bucket, key, ct);
        return response.ResponseStream;
    }

    public async Task DeleteAsync(string bucket, string key, CancellationToken ct = default)
    {
        await _client.DeleteObjectAsync(bucket, key, ct);
    }

    public async Task CopyAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default)
    {
        await _client.CopyObjectAsync(sourceBucket, sourceKey, destBucket, destKey, ct);
    }

    public async Task MoveAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default)
    {
        await CopyAsync(sourceBucket, sourceKey, destBucket, destKey, ct);
        await DeleteAsync(sourceBucket, sourceKey, ct);
    }

    public async Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Expires = DateTime.UtcNow.Add(expiry),
            Verb = HttpVerb.GET
        };
        return await Task.FromResult(_client.GetPreSignedURL(request));
    }
}
