# YMMKeyboard

YMMKeyboard は、YukkuriMovieMaker 4 (YMM4) と連携する自作キーボードプロジェクトです。

このリポジトリでは、ハードウェア・ファームウェア・PC側処理・YMM4プラグインを一元管理しています。

## 特徴

- RP2040 ベースのコントローラ
- USB HID による入力連携
- CherryMX互換キーに対応
- キーはホットスワップ対応のソケットを実装
- YMM4 を選択してなくても入力操作対応


## 必要環境

- Windows 11
- YukkuriMovieMaker 4
- YMMKeyboard本体
- USB 接続環境

## インストール方法

- プラグイン: リリースリンク
- ファームウェア: リリースリンク

プラグインは`YMMKeyboardPlugin.ymme`を起動してください。
ファームウェアのアップデートは、未定です

## 使用方法

各ドキュメントを参照してください。

- [プラグイン](./ymm-plugin/src/YMMKeyboardPlugin/README.md)
- [操作一覧](./docs/action-list.md)
- [現状調査](./docs/action-expansion-current-state.md)
- [手動確認手順](./docs/manual-verification-action-expansion.md)

- [ファームウェア](./firmware/src/RP2040TinyUsb/README.md)

一部の操作は、YMM4 の command 名や item property 名を診断 action で確認してから調整が必要です。

## リポジトリ構成

- `hardware/` : 基板・筐体・部品・ハード補足資料
- `firmware/` : マイコン側実装
- `ymm-plugin/` : YMM4 プラグイン本体

## ライセンス

本リポジトリは MIT License です。詳細は [LICENSE](LICENSE) を参照してください。
配布物に含まれる外部依存については [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。

## Third-Party Notices

See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and `third_party_licenses/` for third-party license details.
