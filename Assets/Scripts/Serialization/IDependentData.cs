// IDependentData.cs (새 파일)
using System;

public interface IDependentData
{
    void RegisterDependencies(DataManager dataManager);
    bool ResolveDependencies(DataManager dataManager);
}