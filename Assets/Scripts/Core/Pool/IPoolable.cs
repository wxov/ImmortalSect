namespace ImmortalSect.Core.Pool
{
    /// <summary>
    /// 可池化对象：Release 回池前由对象池调用 Reset() 重置状态
    /// （位置/激活状态/血量/引用等脏数据），避免复用出 Bug。
    /// </summary>
    public interface IPoolable
    {
        void Reset();
    }
}
