using System;
using System.Collections.Generic;
using System.IO;

public interface IPathResolver
{
    string ResolveManifestPath(string storyName);

    string ResolveRelativePathToManifest(string pathToManifest, params string[] paths);

    string ResolveRelativePathToManifest(string pathToManifest, string path1)
    {
        return ResolveRelativePathToManifest(pathToManifest, new string[] { path1 });
    }
}

public sealed class FilePathResolver : IPathResolver
{
    private readonly string _basePath;

    public FilePathResolver(string basePath)
    {
        _basePath = basePath;
    }

    public string ResolveManifestPath(string storyName)
    {
        var path = Path.Combine(_basePath, storyName, "manifest.json");
        return Path.GetFullPath(path);
    }

    public string ResolveRelativePathToManifest(string pathToManifest, params string[] paths)
    {
        if (Path.IsPathRooted(paths[0]))
        {
            return Path.GetFullPath(Path.Combine(paths));
        }

        var manifestDirectory = Path.GetDirectoryName(pathToManifest);

        var pathsList = new List<string>();
        pathsList.Add(manifestDirectory);
        pathsList.AddRange(paths);

        return Path.GetFullPath(Path.Combine(pathsList.ToArray()));
    }
}

public sealed class WebPathResolver : IPathResolver
{
    private readonly string _basePath;

    public WebPathResolver(string basePath)
    {
        _basePath = basePath;
    }

    public string ResolveManifestPath(string storyName)
    {
        var manifestUri = new Uri(Path.Combine(_basePath, storyName, "manifest.json"));
        return manifestUri.AbsoluteUri;
    }

    public string ResolveRelativePathToManifest(string pathToManifest, params string[] paths)
    {
        var manifestUri = new Uri(pathToManifest);
        var manifestDirectoryUri = new Uri(
            manifestUri,
            Path.GetDirectoryName(manifestUri.AbsolutePath)
        );

        var pathsList = new List<string>();
        pathsList.Add(manifestDirectoryUri.AbsolutePath);
        pathsList.AddRange(paths);

        return new Uri(manifestUri, Path.Combine(pathsList.ToArray())).AbsoluteUri;
    }
}

public sealed class AndroidPathResolver : IPathResolver
{
    private readonly string _basePath;

    public AndroidPathResolver(string basePath)
    {
        _basePath = basePath;
    }

    public string ResolveManifestPath(string storyName)
    {
        var path = Path.Combine(_basePath, storyName, "manifest.json");
        return path;
    }

    public string ResolveRelativePathToManifest(string pathToManifest, params string[] paths)
    {
        var manifestDirectory = pathToManifest.Substring(0, pathToManifest.LastIndexOf("/"));

        var pathsList = new List<string>();
        pathsList.Add(manifestDirectory);
        pathsList.AddRange(paths);

        var path = Path.Combine(pathsList.ToArray());

        // todo: "../" is not supported
        path = path.Replace("/./", "/");

        return path;
    }
}
