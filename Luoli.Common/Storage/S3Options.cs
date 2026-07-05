namespace Luoli.Common.Storage;

/// <summary>
/// S3 兼容对象存储配置。
/// </summary>
public class S3Options
{
    /// <summary>
    /// S3 兼容服务端点，如 http://minio:9000。
    /// </summary>
    public string Endpoint { get; set; } = "";

    /// <summary>
    /// Access Key。
    /// </summary>
    public string AccessKey { get; set; } = "";

    /// <summary>
    /// Secret Key。
    /// </summary>
    public string SecretKey { get; set; } = "";

    /// <summary>
    /// Region，默认 us-east-1。
    /// </summary>
    public string Region { get; set; } = "us-east-1";

    /// <summary>
    /// 是否使用 SSL，默认 false（自托管环境通常不使用）。
    /// </summary>
    public bool UseSsl { get; set; } = false;

    /// <summary>
    /// 强制 Path Style 访问（MinIO 等自托管服务需要）。
    /// </summary>
    public bool ForcePathStyle { get; set; } = true;
}
