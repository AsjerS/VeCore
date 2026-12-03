using System.Reflection;
using System.Text.RegularExpressions;
using Tomlyn;
using Tomlyn.Model;

namespace VeCore;

public abstract class AppConfigHandler<TAppConfig, TAppInfo>
    where TAppConfig : AppConfigHandler<TAppConfig, TAppInfo>, IConfigMigrations, new()
    where TAppInfo : IAppInfo
{
    private const string VersionKey = nameof(ConfigVersion_DoNotModify);
    protected static int TargetVersion => TAppConfig.Migrations.Length + 1;

    public int ConfigVersion_DoNotModify { get; set; } = TargetVersion;

    public static TAppConfig? Load(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            string tomlText = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(tomlText))
                return null;

            var config = TomlSerializer.Deserialize<TAppConfig>(tomlText)
                ?? new TAppConfig();

            if (TryMigrate(ref tomlText) || !HasAllKeys(tomlText))
                config.Save(filePath);

            return config;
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

    private static bool TryMigrate(ref string tomlText)
    {
        if (tomlText.Contains($"{VersionKey} = {TargetVersion}", StringComparison.Ordinal))
            return false;

        TomlTable? model = TomlSerializer.Deserialize<TomlTable>(tomlText);
        if (model is null) return false;

        int currentVersion = model.TryGetValue(VersionKey, out var verObj)
            && verObj is long l
            ? (int)l
            : 1;

        if (currentVersion >= TargetVersion) return false;

        var migrations = TAppConfig.Migrations;
        for (int i = currentVersion - 1; i < migrations.Length; i++)
            migrations[i](model);

        model[VersionKey] = TargetVersion;
        tomlText = TomlSerializer.Serialize(model);
        return true;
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

public interface IConfigMigrations
{
    static abstract Action<TomlTable>[] Migrations { get; }
}

internal static partial class TomlFormat
{
    [GeneratedRegex(@"(\r?\n)+\[")]
    public static partial Regex SectionSpacingRegex();
}
