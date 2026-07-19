namespace Luoli.Common.Device;

/// <summary>
/// 设备抽象接口。所有硬件设备（PLC、相机等）必须实现此接口。
/// </summary>
public interface IDevice
{
    /// <summary>
    /// 连接设备。
    /// </summary>
    Task ConnectAsync(CancellationToken ct = default);

    /// <summary>
    /// 断开设备连接。
    /// </summary>
    Task DisconnectAsync(CancellationToken ct = default);

    /// <summary>
    /// 初始化设备（加载配置、握手等）。
    /// </summary>
    Task InitializeAsync(CancellationToken ct = default);

    /// <summary>
    /// 设备是否处于连接状态。
    /// </summary>
    bool IsConnected { get; }
}
