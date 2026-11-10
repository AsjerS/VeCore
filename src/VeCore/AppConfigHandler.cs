using System.Reflection;
using System.Text.RegularExpressions;
using Tomlyn;

namespace VeCore;

public abstract class AppConfigHandler<TAppConfig, TAppInfo>
    where TAppConfig : AppConfigHandler<TAppConfig, TAppInfo>, new()
    where TAppInfo : IAppInfo
{
    public static TAppConfig? Load(string filePath)
    {
        try
        {
            if (File.Exists(filePath) && new FileInfo(filePath).Length > 0)
            {
                string tomlText = File.ReadAllText(filePath);
                var config = TomlSerializer.Deserialize<TAppConfig>(tomlText) ?? new TAppConfig();

                if (!HasAllKeys(tomlText))
                {
                    config.Save(filePath);
                }

                return config;
            }

            return null;
        }
        catch (Exception ex)
        {
            if (AppDialogs<TAppInfo>.Confirm(
                $"Failed to read configuration:\n\n{ex.Message}\n\nReset to defaults?",
                MessageBoxIcon.Warning))
            {
                return new TAppConfig().Save(filePath);
            }

            return null;
        }
    }

    public static string FormatToml(string toml) =>
        TomlFormat.SectionSpacingRegex()
            .Replace(toml, $"{Environment.NewLine}{Environment.NewLine}[")
            .Trim()
            + Environment.NewLine;

    public TAppConfig Save(string filePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        string serialized = TomlSerializer.Serialize((TAppConfig)this);
        File.WriteAllText(filePath, FormatToml(serialized));
        return (TAppConfig)this;
    }

    private static bool HasAllKeys(string tomlText) =>
        typeof(TAppConfig)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .SelectMany(prop =>
            {
                if (prop.PropertyType.IsClass && prop.PropertyType != typeof(string))
                {
                    return prop.PropertyType
                        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Select(subProp => subProp.Name)
                        .Prepend($"[{prop.Name}]");
                }

                return [prop.Name];
            })
            .All(token => tomlText.Contains(token, StringComparison.OrdinalIgnoreCase));
}

internal static partial class TomlFormat
{
    [GeneratedRegex(@"(\r?\n)+\[")]
    public static partial Regex SectionSpacingRegex();
}
