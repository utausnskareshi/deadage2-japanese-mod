namespace DeadAge2JP.Core.Steam;

/// <summary>
/// ゲームの配信元。エラー時の案内（ゲームのファイルを元に戻す方法）と画面の表示を切り替えるために使う。
/// </summary>
public enum GameStore
{
    /// <summary>Steam 版。</summary>
    Steam,

    /// <summary>GOG 版（GOG GALAXY、または GOG のオフラインインストーラーで入れたもの）。</summary>
    Gog,
}

/// <summary>
/// 検出した Dead Age 2 のインストール情報。
/// <para>
/// 名前空間は Steam 版だけに対応していた頃のまま。GOG 版の対応で、中身は配信元を問わない形にした
/// （名前空間を移すと全ファイルの using を書き換えることになるため、既存のコードを動かさないことを優先した）。
/// </para>
/// </summary>
/// <param name="RootDir">ゲームフォルダ（DeadAge2.exe があるフォルダ）。</param>
/// <param name="BuildId">配信元のビルド ID（Steam は appmanifest の buildid、GOG はレジストリの BUILDID。不明なら null）。</param>
/// <param name="BetaBranch">Steam で選択中のベータブランチ名（公開版・GOG 版なら null）。</param>
/// <param name="StateFlags">Steam の appmanifest の StateFlags（4 = 完全にインストール済み。GOG 版は null）。</param>
/// <param name="Store">配信元。省略時は Steam（GOG 版の対応前からの呼び出しを変えずに済むようにするため）。</param>
/// <param name="Version">配信元が示すゲームの版（GOG のレジストリの ver。Steam 版は null）。</param>
public sealed record GameInstallation(
    string RootDir,
    string? BuildId,
    string? BetaBranch,
    int? StateFlags,
    GameStore Store = GameStore.Steam,
    string? Version = null)
{
    /// <summary>テキストと UI フォントを含むバンドルのフルパス。</summary>
    public string DataBundlePath => Path.Combine(RootDir, GameConstants.DataBundleRelativePath);

    /// <summary>GUI プレハブとフォントの複製を含むバンドルのフルパス。</summary>
    public string PrefabsBundlePath => Path.Combine(RootDir, GameConstants.PrefabsBundleRelativePath);

    /// <summary>ゲームの Managed フォルダ。</summary>
    public string ManagedDir => Path.Combine(RootDir, GameConstants.ManagedDirRelativePath);

    /// <summary>Steam 上で更新待ち・ダウンロード途中など、完全にインストールされた状態でないか（Steam 版だけ判定できる）。</summary>
    public bool HasPendingSteamUpdate => Store == GameStore.Steam && StateFlags is int flags && flags != 4;

    /// <summary>画面やログに出す、配信元と版の説明（例: 「Steam 版（ビルド 20299076）」）。</summary>
    public string Description => StoreTexts.Describe(this);

    /// <summary>パッチで書き換える対象ファイル（ゲームフォルダからの相対パス）。</summary>
    public static IReadOnlyList<string> PatchTargets { get; } =
        [GameConstants.DataBundleRelativePath, GameConstants.PrefabsBundleRelativePath];

    /// <summary>
    /// 必須ファイルがそろっているかを確認し、足りないもの（相対パス）を返す。空ならゲームとして有効。
    /// </summary>
    public static IReadOnlyList<string> FindMissingFiles(string rootDir)
    {
        string[] required =
        [
            GameConstants.ExecutableName,
            GameConstants.DataBundleRelativePath,
            GameConstants.PrefabsBundleRelativePath,
            Path.Combine(GameConstants.ManagedDirRelativePath, "Assembly-CSharp.dll"),
            Path.Combine(GameConstants.ManagedDirRelativePath, "Unity.TextMeshPro.dll"),
        ];
        return required.Where(relative => !File.Exists(Path.Combine(rootDir, relative))).ToList();
    }
}
