# 冒険終了画面

- [承認済みプレビュー](preview.png)
- [編集用 HTML](index.html)。URL 末尾の `?state=retreat` で撤退時の表示を確認できる
- Figma の編集用フレームは [勝利](https://www.figma.com/design/H3QLZj6oF0GYvy5kYxZXwB/?node-id=235-5475) と [撤退](https://www.figma.com/design/H3QLZj6oF0GYvy5kYxZXwB/?node-id=235-5533)

ボス戦の勝利時と敗北による撤退時に、戦闘シーンの `ResultDialog` を全画面で表示する。到達階層と戦闘種別ごとの勝数は、履歴保存と同じ結果データを参照する。HP と所持ゴールドは冒険終了時点の値を表示する。

「カード・レリック一覧」では、冒険終了時点のデッキと所持レリックを確認できる。「結果に戻る」で冒険結果へ戻り、「ホームへ」でメインシーンに遷移する。

背景のみを既存の迷宮イラストから合成し、キャラクター、文字、アイコンと操作部品は個別のレイヤーで配置した。
