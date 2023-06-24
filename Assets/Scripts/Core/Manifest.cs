using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

public sealed class SerializedManifest
{
    public string Name;
    public string PathToDialogue;
    public string PathToImages;
}

public sealed class Manifest
{
    public string PathToManifest;
    public SerializedManifest Data;

    public void LoadFromFile(string pathToManifest)
    {
        PathToManifest = pathToManifest;
        var json = File.ReadAllText(pathToManifest);
        Data = JsonConvert.DeserializeObject<SerializedManifest>(json);
    }

    public string ResolvePath(params string[] paths)
    {
        if (Path.IsPathRooted(paths[0]))
        {
            return Path.GetFullPath(Path.Combine(paths));
        }

        var manifestDirectory = Path.GetDirectoryName(PathToManifest);

        var pathsList = new List<string>();
        pathsList.Add(manifestDirectory);
        pathsList.AddRange(paths);

        return Path.GetFullPath(Path.Combine(pathsList.ToArray()));
    }
}
