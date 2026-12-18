using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace STranslate.Core;

/// <summary>
///     https://github1s.com/Flow-Launcher/Flow.Launcher/blob/dev/Flow.Launcher.Core/Plugin/PluginAssemblyLoader.cs#L11-L53
/// </summary>
public class PluginAssemblyLoader : AssemblyLoadContext
{
    private readonly AssemblyName _assemblyName;
    private readonly AssemblyDependencyResolver _resolver;

    internal PluginAssemblyLoader(string assemblyFilePath)
    {
        _resolver = new AssemblyDependencyResolver(assemblyFilePath);
        _assemblyName = new AssemblyName(Path.GetFileNameWithoutExtension(assemblyFilePath));
    }

    internal Type? FromAssemblyGetTypeOfInterface(Assembly assembly, Type type)
    {
        var allTypes = assembly.ExportedTypes;
        return allTypes.FirstOrDefault(o => o.IsClass && !o.IsAbstract && o.GetInterfaces().Any(t => t == type));
    }

    internal Assembly LoadAssemblyAndDependencies() => LoadFromAssemblyName(_assemblyName);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);

        // When resolving dependencies, ignore assembly depenedencies that already exits with Flow.Launcher
        // Otherwise duplicate assembly will be loaded and some weird behavior will occur, such as WinRT.Runtime.dll
        // will fail due to loading multiple versions in process, each with their own static instance of registration state
        var existAssembly = Default.Assemblies.FirstOrDefault(x => x.FullName == assemblyName.FullName);
        if (existAssembly != null)
            return existAssembly;

        if (assemblyPath != null && File.Exists(assemblyPath))
            return LoadFromAssemblyPath(assemblyPath);

        // 插件目录未携带的共享依赖（例如宿主 Costura 内嵌的 Microsoft.Windows.SDK.NET / WinRT.Runtime），
        // 回退到默认上下文按需解析，避免每个插件目录重复携带 25 MB 的投影程序集。
        return Assembly.Load(assemblyName);
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return string.IsNullOrEmpty(path) ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
    }
}
