# 合成防线

回合制合成塔防。每回合选择召唤、移动、合成或等待，守住六条战线上的三波进攻。

## 在 Unity 中试玩

1. 用 Unity 6000.6.11f1 打开工程。
2. 打开 [BattleDemo](Assets/Scenes/BattleDemo.unity)，点击 Play。
3. 点击「召唤」再点空格，或点已有防御塔，再点空格移动、点同类同星塔合成。点「等待」可直接结算回合。右键或 Esc 可以取消选择。
4. 结算页点击「再战一局」恢复初始棋盘。

选中场景中的 `Battle` 对象，可在 `BattleController` 的 `Configuration` 中调整塔、敌人、召唤队列和首关出怪表。[游戏设计与复测路线](docs/game-design.md) · [验收记录](docs/p0-verification.md)
