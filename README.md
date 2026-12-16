# Neko Relic

猫の探検家と、遺物の力で姿を変えた迷宮へ。**Neko Relic** は、分岐する全 8 フロアを進みながらデッキを育てる、ターン制のローグライク・デッキ構築ゲームです。

![Neko Relic キービジュアル。迷宮の奥で金色に光る宝箱を見つけた猫の探検家](Media/key-visual.png)

## ゲームプレイ

ロビーで猫の探検家を選び、初期デッキを持って迷宮に挑みます。目標は **最上階のボスを倒すこと**。戦闘で手に入れたカードをデッキに加え、分岐する地図から次に進む部屋を選びます。途中で HP が尽きると撤退となり、その冒険は終了します。

| 攻撃する敵を選ぶ | ターンを終えて手札を引き直す | 戦闘後にカードを選ぶ |
| :---: | :---: | :---: |
| ![攻撃カードを敵に向けてドラッグすると、対象までのガイドが表示される](Media/aiming.png) | ![ターン終了時に手札を回収し、次の手札を扇状に配るアニメーション](Media/turn.webp) | ![戦闘報酬として提示された3枚のカード](Media/card-reward.png) |

### 敵の予告を読んで、手札を使う

自分のターンは基本的に手札 5 枚、エナジー 3 で始まります。カードを使うと、そのカードに書かれたコスト分のエナジーを消費します。攻撃カードは狙った敵にドラッグし、防御カードで得たブロックは敵から受けるダメージを軽減します。

たとえば、次に攻撃してくる敵があと一撃で倒せるなら、先にその敵を倒して攻撃を防げます。倒しきれないなら、防御にエナジーを残すか、多少のダメージを覚悟で攻めるかを選びます。

### 次の戦闘に向けて、デッキと進路を決める

山札が尽きると、捨て札をシャッフルして再び山札にします。戦闘報酬でカードを増やすほど選択肢は広がりますが、狙ったカードを引くまでに時間がかかることもあります。報酬を見送ったり、補給所で不要なカードを削除したりして、デッキを小さく保つこともできます。

地図の分岐では、残り HP や所持金に合わせて進路を選びます。HP が少なければ休憩できる補給所へ、余裕があれば遺物やポーションを求めて[宝箱](Media/treasure.png)のある部屋へ向かう、といった判断ができます。補給所ではカードの強化や買い物もできます。冒険を中断した場合は、最後のチェックポイントから再開できます。

帰還後はロビーで[直近の冒険結果](Media/result.png)や、発見したカード・遺物の図鑑を確認できます。

> 画面は開発中に Unity で記録したものです。撮影時期により表示言語や UI が異なります。

## 開発体制と AI の活用

2026 年 5 月に始めた個人開発プロジェクトです。戦闘ルールや画面操作などのゲームデザインと、ゲームの状態管理や各クラスの責務分担を含むプログラム設計は、主に私が担当しています。

生成 AI は、仕様を練る際の議論や見落としの洗い出しに加え、決めた設計に沿ったコードの実装やテストの作成にも活用しています。

現在は最初のチャプターを中心に、ゲームバランス、保存と再開の信頼性、モバイル実機での操作感を検証・改善しています。

## 技術的な取り組み

Unity 6000.3.10f1 / C# 9.0 で開発しています。自作の TFramework でシーン、UI、保存、ローカライズを管理し、依存関係の注入に VContainer、非同期処理に UniTask を使用しています。

### ゲームの進行と UI の状態管理

戦闘中に地図を開いても、手札やエナジーはそのままです。一方、報酬画面から開いた地図では、次の部屋を選ぶと冒険が進みます。同じ地図を複数の場面で使うため、進行を確定する条件は画面の開閉処理から切り離しています。

- **進行の判定**　[BattleSceneFlowService](DungeonUnity/Assets/Scripts/Runtime/InGame/Battle/Services/BattleSceneFlowService.cs) が現在の状態と移動先を確認し、移動が成立した時点で前の部屋の報酬処理を終えます。
- **表示の更新**　[BattleSnapshotFactory](DungeonUnity/Assets/Scripts/Runtime/InGame/Battle/Services/BattleSnapshotFactory.cs) がゲームの状態から表示用の Snapshot を作ります。Presenter と [Coordinator](DungeonUnity/Assets/Scripts/Runtime/InGame/Battle/BattleSceneUiCoordinator.cs) がその内容を各画面に反映します。
- **回帰テスト**　[EditMode](DungeonUnity/Assets/Tests/EditMode/BattleSceneFlowServiceTests.cs) では移動できない地点を選んでも未取得の報酬が残ることを、[PlayMode](DungeonUnity/Assets/Tests/PlayMode/BattlePresentationPlayModeTests.cs) では地図を閉じると元の戦闘に戻れることを検証します。

### 実装の入口

| 課題                       | 実装方針                                                                                | コードの入口                                                                                                   |
| -------------------------- | --------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| 定義データと実行状態の分離 | 初期 SO データから CSV / MasterData へ移行し、Facade で runtime DTO に変換              | [BattleMasterDataFacade](DungeonUnity/Assets/Scripts/Runtime/InGame/Battle/Services/BattleMasterDataFacade.cs) |
| ロビーの画面遷移と入力管理 | TFramework と Addressables で Page / Dialog を開き、画面のライフサイクルに合わせて入力を登録・解除 | [MainSceneUiCoordinator](DungeonUnity/Assets/Scripts/Runtime/OutGame/Main/Controller/MainSceneUiCoordinator.cs) |
| カード図鑑の表示コスト     | スクロールの可視範囲に応じてセルを再利用し、表示データと入力を差し替え                   | [RecyclingGridView](DungeonUnity/Assets/Scripts/Runtime/Common/UI/List/RecyclingGridView.cs) |
| 図鑑と冒険結果の保存       | 再開用のチェックポイントとは別に、カード・レリックの発見状況と直近の冒険結果を保存          | [CollectionProgressService](DungeonUnity/Assets/Scripts/Runtime/InGame/Save/Services/CollectionProgressService.cs) |
| 探索と復元の再現性         | seed によるマップ生成、接続に基づく移動判定、チェックポイント保存                       | [BattleMapGenerator](DungeonUnity/Assets/Scripts/Runtime/InGame/Battle/Services/BattleMapGenerator.cs)         |
| 変更時の回帰確認           | EditMode で戦闘進行やデータ変換を、PlayMode でロビーの画面遷移や入力の復帰を確認          | [EditMode の例](DungeonUnity/Assets/Tests/EditMode/BattleSceneFlowServiceTests.cs) / [PlayMode の例](DungeonUnity/Assets/Tests/PlayMode/OutGame/MainMenuNavigationPlayModeTests.cs) |
| 手札と画面の操作 | ドラッグの取消、配札中の入力制御、地図から戦闘への復帰を PlayMode で検証 | [BattlePresentationPlayModeTests](DungeonUnity/Assets/Tests/PlayMode/BattlePresentationPlayModeTests.cs) |

MasterData の編集元は別リポジトリ Dungeon-data の CSV です。Unity に取り込んだ ScriptableObject から、Facade を通じてゲーム実行時のデータに変換します。

## 主要ディレクトリ

| パス                                                | 用途                             |
| --------------------------------------------------- | -------------------------------- |
| [Media/](Media/) | 公開用のキービジュアル、スクリーンショット、アニメーション |
| `DungeonUnity/`                                     | Unity プロジェクト               |
| `DungeonUnity/Assets/Scripts/Runtime/`              | Battle、Save、OutGame、SceneFlow |
| `DungeonUnity/Assets/Scripts/Generated/MasterData/` | 自動生成されたデータ型           |
| `DungeonUnity/Assets/Data/MasterData/`              | インポート済みデータ容器         |
| `DungeonUnity/Assets/Tests/`                        | EditMode / PlayMode テスト       |

## 開発環境と検証

Unity 6000.3.10f1 / C# 9.0 を使用します。Unity Hub で `DungeonUnity/` を開き、コンパイルとビルドを Unity Editor で行います。テストは Window → General → Test Runner から実行します。

## 開発の歩み

| 段階                        | 時期               | 積み上げた内容                                                                                                   |
| --------------------------- | ------------------ | ---------------------------------------------------------------------------------------------------------------- |
| Phase 1：基礎サイクル       | 2026 年 5 月       | Unity とフレームワークの導入、シーン遷移、最小バトル、ScriptableObject（SO）による仮データ、初期 EditMode テスト |
| Phase 2：構造とデータの整備 | 5 月下旬〜6 月上旬 | MasterData への移行、View / Presenter と Page / Dialog の整理、Addressables、多敵戦闘、RunProfile 入口           |
| Phase 3：ゲームプレイの拡張 | 6 月〜7 月         | 保存・再開、報酬・ショップ・イベント、Relic / Potion、Upgrade / Exhaust、マップ生成、PlayMode テスト             |
| Phase 4：ロビーと冒険画面の整備 | 10 月〜 | タイトルとロビーの刷新、図鑑と冒険結果の接続、新規開始と再開の導線、敵の行動予告と実行の整合性、冒険ヘッダーの共通化、手札操作と画面遷移の演出 |

各段階の実装内容、対応する Git 履歴、今後の優先順は [ROADMAP.md](ROADMAP.md) にまとめています。
