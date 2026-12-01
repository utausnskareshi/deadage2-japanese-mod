using System.Text.Json;
using DeadAge2JP.Core.Steam;
using Microsoft.Win32;

namespace DeadAge2JP.Core.Gog;

/// <summary>
/// GOG 版 Dead Age 2 のインストール先を自動検出する。
/// <para>
/// GOG GALAXY でも GOG のオフラインインストーラーでも、インストール時にレジストリ
/// HKLM\SOFTWARE\WOW6432Node\GOG.com\Games\{製品 ID} へ場所（path）・版（ver）・ビルド ID（BUILDID）が書かれる。
/// ゲームフォルダには goggame-{製品 ID}.info（JSON。buildId を含む）が置かれる。
/// </para>
/// </summary>
public static class GogGameLocator
{
    /// <summary>
    /// GOG のインストール情報があるレジストリキー。インストーラーは 32 ビットなので通常は WOW6432Node 側に書かれる。
    /// 念のため 64 ビット側も見る。
    /// </summary>
    private static readonly string[] RegistryKeys =
    [
        $@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\GOG.com\Games\{GameConstants.GogProductId}",
        $@"HKEY_LOCAL_MACHINE\SOFTWARE\GOG.com\Games\{GameConstants.GogProductId}",
    ];

    /// <summary>レジストリから読んだ GOG のインストール情報（値が無い項目は null）。</summary>
    /// <param name="Path">インストール先（path）。</param>
    /// <param name="Version">ゲームの版（ver。例: 1.118-fix）。</param>
    /// <param name="BuildId">ビルド ID（BUILDID）。</param>
    public sealed record GogRegistryInfo(string? Path, string? Version, string? BuildId);

    /// <summary>このPCから GOG 版の Dead Age 2 を探す。</summary>
    public static GameLocateResult Locate()
    {
        var log = new List<string>();
        if (!OperatingSystem.IsWindows())
        {
            log.Add("Windows 以外では GOG 版の自動検出に対応していません。");
            return new GameLocateResult(null, log);
        }

        foreach (var key in RegistryKeys)
        {
            var info = ReadRegistry(key);
            if (info is null)
            {
                log.Add($"GOG のインストール情報なし: {key}");
                continue;
            }
            var found = FromRegistryInfo(info, log);
            if (found is not null)
            {
                return new GameLocateResult(found, log);
            }
        }
        return new GameLocateResult(null, log);
    }

    /// <summary>
    /// レジストリの情報が指す場所を GOG 版のゲームフォルダとして検証して返す（不足があれば理由を記録して null）。
    /// </summary>
    public static GameInstallation? FromRegistryInfo(GogRegistryInfo info, List<string> log)
    {
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(log);
        if (string.IsNullOrWhiteSpace(info.Path))
        {
            log.Add("GOG のインストール情報に場所（path）がありません。");
            return null;
        }

        string gameDir;
        try
        {
            // 末尾の区切り文字はそろえておく（ドライブ直下の "C:\" のような根は TrimEndingDirectorySeparator が残す）
            gameDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(info.Path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // レジストリの値は利用者の環境しだいで何でも入りうるため、パスとして解釈できなければ記録して諦める
            log.Add($"GOG のインストール先をパスとして解釈できません（{info.Path}）: {ex.Message}");
            return null;
        }

        var missing = GameInstallation.FindMissingFiles(gameDir);
        if (missing.Count > 0)
        {
            log.Add($"GOG 版のゲームフォルダ {gameDir}: 必須ファイル不足（{string.Join(", ", missing)}）");
            return null;
        }

        var buildId = string.IsNullOrWhiteSpace(info.BuildId) ? ReadInfoBuildId(gameDir, log) : info.BuildId;
        var version = string.IsNullOrWhiteSpace(info.Version) ? null : info.Version;
        log.Add($"検出: {gameDir}（GOG 版 {version ?? "版不明"}、build {buildId ?? "不明"}）");
        return new GameInstallation(gameDir, buildId, null, null, GameStore.Gog, version);
    }

    /// <summary>
    /// 指定フォルダを GOG 版のゲームフォルダとして検証して返す（手動指定や CLI 用）。
    /// 必須ファイルがそろい、goggame-{製品 ID}.info があるときだけ GOG 版とみなす（無ければ null）。
    /// 版（ver）はレジストリにしか無いため、レジストリの場所がこのフォルダと同じときだけ補う。
    /// </summary>
    public static GameInstallation? FromDirectory(string rootDir)
    {
        var full = Path.GetFullPath(rootDir);
        if (GameInstallation.FindMissingFiles(full).Count > 0 || !File.Exists(Path.Combine(full, GameConstants.GogInfoFileName)))
        {
            return null;
        }
        var log = new List<string>();
        var buildId = ReadInfoBuildId(full, log);
        string? version = null;
        if (OperatingSystem.IsWindows())
        {
            version = RegistryKeys
                .Select(ReadRegistry)
                .FirstOrDefault(info => info?.Path is { } path && IsSameDirectory(path, full))
                ?.Version;
        }
        return new GameInstallation(full, buildId, null, null, GameStore.Gog, string.IsNullOrWhiteSpace(version) ? null : version);
    }

    /// <summary>
    /// goggame-{製品 ID}.info（JSON）からビルド ID を読む純粋関数。
    /// 形式が違う・壊れている場合は null（ビルド ID は表示と記録にしか使わないため、不明として続行できる）。
    /// </summary>
    public static string? ParseInfoBuildId(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("buildId", out var buildId)
                && buildId.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(buildId.GetString())
                ? buildId.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>ゲームフォルダの goggame-*.info からビルド ID を読む（読めなければ理由を記録して null）。</summary>
    private static string? ReadInfoBuildId(string gameDir, List<string> log)
    {
        var path = Path.Combine(gameDir, GameConstants.GogInfoFileName);
        if (!File.Exists(path))
        {
            log.Add($"{GameConstants.GogInfoFileName} がありません（ビルド ID は不明として続行）: {path}");
            return null;
        }
        try
        {
            var buildId = ParseInfoBuildId(File.ReadAllText(path));
            if (buildId is null)
            {
                log.Add($"{GameConstants.GogInfoFileName} からビルド ID を読めませんでした（不明として続行）: {path}");
            }
            return buildId;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Add($"{GameConstants.GogInfoFileName} を読めませんでした（ビルド ID は不明として続行）: {ex.Message}");
            return null;
        }
    }

    /// <summary>レジストリキーの値を読む（キーが無ければ null）。</summary>
    private static GogRegistryInfo? ReadRegistry(string key)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }
        // Registry.GetValue はキーが無いと null を返す（値の名前は大文字小文字を区別しない）
        var path = Registry.GetValue(key, "path", null);
        if (path is null && Registry.GetValue(key, "gameID", null) is null)
        {
            return null;
        }
        return new GogRegistryInfo(
            path as string,
            Registry.GetValue(key, "ver", null) as string,
            Registry.GetValue(key, "BUILDID", null) as string);
    }

    /// <summary>2 つのフォルダパスが同じ場所を指すか（大文字小文字・末尾の区切り文字の違いを無視。解釈できなければ別とみなす）。</summary>
    private static bool IsSameDirectory(string left, string right)
    {
        try
        {
            return string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }
}
