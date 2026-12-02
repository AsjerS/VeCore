namespace VeCore;

public interface IAppInfo
{
    static abstract string Name { get; }
    static virtual bool RequiresElevation => false;
}
