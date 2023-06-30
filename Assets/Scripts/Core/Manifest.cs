using Newtonsoft.Json;

public sealed class SerializedManifest
{
    public string Name;
    public string PathToDialogue;
    public string PathToImages;
}

public sealed class Manifest
{
    public readonly string PathToManifest;
    public SerializedManifest Data;

    public Manifest(string pathToManifest)
    {
        PathToManifest = pathToManifest;
    }

    public void LoadFromJson(string json)
    {
        Data = JsonConvert.DeserializeObject<SerializedManifest>(json);
    }
}
