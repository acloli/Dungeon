# 迷宮イベントの選択肢

各言語の選択肢は `[行動] 短い結果` で記述する。利得は `<gain>…</gain>`、代償は `<loss>…</loss>` で部分ごとに囲める。例は `[取引する] <gain>100ゴールドを得る</gain> <loss>HPを10失う</loss>`。離脱などの中立操作はタグを省略する。タグは表示のみを制御するため、効果の種類と値は既存の効果定義と照合する。同一イベント内の ChoiceId は一意にする。挿絵は EventMaster.ImageId を BattlePresentationCatalog.Artwork に登録する。
