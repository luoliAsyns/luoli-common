namespace Luoli.Common.Storage;

/// <summary>
/// 对象存储抽象接口。支持上传、下载、删除、S3内部复制/移动、预签名URL。
/// </summary>
public interface IObjectStorage
{
    /// <summary>
    /// 上传对象到指定 bucket。
    /// </summary>
    Task UploadAsync(string bucket, string key, Stream stream, CancellationToken ct = default);

    /// <summary>
    /// 下载对象。调用方负责释放返回的 Stream。
    /// </summary>
    Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default);

    /// <summary>
    /// 删除对象。
    /// </summary>
    Task DeleteAsync(string bucket, string key, CancellationToken ct = default);

    /// <summary>
    /// S3 服务端复制（对象不经过本地）。
    /// </summary>
    Task CopyAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default);

    /// <summary>
    /// S3 服务端移动（Copy + Delete）。
    /// </summary>
    Task MoveAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default);

    /// <summary>
    /// 生成预签名 URL。
    /// </summary>
    Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default);
}
