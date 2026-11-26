namespace DemoApi.Models.Common
{
    /// <summary>
    /// 支持乐观并发的更新参数：实现该接口的 DTO 可携带查询时拿到的版本号，
    /// 服务端据此检测"读取后数据已被他人修改"的冲突并返回 409
    /// </summary>
    public interface IVersionedUpdateDto
    {
        /// <summary>
        /// 查询结果中的 Version；为空时不做客户端版本比对（仍保留服务端读写窗口内的并发保护）
        /// </summary>
        uint? Version { get; set; }
    }
}