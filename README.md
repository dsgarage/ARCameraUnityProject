# ARCamera Unity Project

Unity 6 (6000.1.11f1) を使用したARカメラ実装プロジェクトです。

## プロジェクト概要
このプロジェクトは、Unity + ARFoundationを使用してiOS/Android両プラットフォームで動作する高品質なARカメラアプリケーションの実装を目的としています。

## 主な機能
- **写真撮影機能**: AR Foundation の XRCpuImage を使用した高品質静止画撮影
- **動画撮影機能**: ネイティブプラグインを使用した動画録画（iOS/Android対応）
- **クロスプラットフォーム**: 共通インターフェースによるiOS/Android両対応

## プロジェクト構成
```
Assets/
├── ARCamera.asmdef          # アセンブリ定義
├── Docs/                    # ドキュメント
├── Plugins/                 # ネイティブプラグイン
│   ├── Android/            # Android用ネイティブコード
│   └── iOS/                # iOS用ネイティブコード
├── Runtime/                 # ランタイムスクリプト
│   └── Capture/            # キャプチャ機能
└── Samples/                # サンプルシーン
```

## セットアップ手順
1. Unity 6 (6000.1.11f1) でプロジェクトを開く
2. Package Managerから以下をインストール:
   - AR Foundation 6.x
   - ARKit XR Plugin (iOS)
   - ARCore XR Plugin (Android)

## 関連リポジトリ
- [メインリポジトリ](https://github.com/dsgarage/ARCamera)
- [Wiki](https://github.com/dsgarage/ARCamera/wiki)

---

🤖 Generated with [Claude Code](https://claude.ai/code)

Co-Authored-By: Claude <noreply@anthropic.com>