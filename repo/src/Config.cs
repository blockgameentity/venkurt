using System.IO;
using System.Linq;
using Tomlyn;
using Tomlyn.Model;

namespace venkurt;

public class Config
{
    private const string Template = """
plugins = [
${PLUGS}
]

[custom_patches]
enabled = false
directory = ""

[sparse]
${SPARSE}
""";

    public readonly TomlTable Model;

    public Config()
    {
        if (!File.Exists(Constants.Config))
        {
            var singlePlugins =
                Constants.Plugins.UrlCollection.Plugins.Aggregate("", (current, plug) => current + $"   \"{plug}\",\n");
            var singleSparse = Constants.Plugins.UrlCollection.PluginsSparse.Aggregate("",
                (current, spars) => current + $"\"{spars.Key}\" = \"{spars.Value}\"\n");
            // setup template
            var fixedTemplate = Template
                .Replace("${PLUGS}", singlePlugins)
                .Replace("${SPARSE}", singleSparse);
            
            using var file = File.CreateText(Constants.Config);
            file.Write(fixedTemplate);
        }
        
        Model = Toml.ToModel(File.ReadAllText(Constants.Config));
    }

    public void SaveToDisk()
    {
        File.Delete(Constants.Config);
        using var file = File.CreateText(Constants.Config);
        file.Write(Toml.FromModel(Model));
    }
}