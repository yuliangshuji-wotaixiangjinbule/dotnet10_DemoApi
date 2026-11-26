namespace DemoApi.Models.Common
{
    /// <summary>
    /// 分页结果
    /// </summary>
    /// <typeparam name="T">列表元素类型</typeparam>
    /// <param name="Items">当前页数据</param>
    /// <param name="Total">总记录数</param>
    /// <param name="PageIndex">当前页码，从 1 开始</param>
    /// <param name="PageSize">每页数量</param>
    public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int PageIndex, int PageSize)
    {
        /// <summary>
        /// 总页数
        /// </summary>
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
    }
}
