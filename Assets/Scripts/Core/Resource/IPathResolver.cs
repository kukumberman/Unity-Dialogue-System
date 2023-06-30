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
        var path = Path.Combine(_basePath, "..", "stories", storyName, "manifest.json");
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
        var baseUri = new Uri(_basePath);
        var manifestUri = new Uri(baseUri, Path.Combine("stories", storyName, "manifest.json"));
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
