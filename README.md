# SE7ENGAMESTUDIO – Unity Dev Test

Char9 xuất phát cạnh tủ đồ ở phòng 1, mở cửa ống thông gió, bò sang phòng 2, bấm nút để bung các bậc platform,
vượt bẫy và vực, rồi mở cửa cuối ống thông gió phòng 2 để hoàn thành.

- **Unity:** 6000.4.10f1 (URP), Input System mới
- **Scene:** `Assets/_Project/Scenes/Game.unity`
- **Bản build Windows:** `Builds/Windows/` (xem phần Build)

## Điều khiển

| Phím | Hành động |
|---|---|
| W A S D | Di chuyển (theo hướng camera) |
| Space | Nhảy |
| Giữ chuột trái + kéo | Xoay camera |
| Lăn chuột | Zoom camera |
| Click chuột trái vào icon `!` | Tương tác (cửa, nút bấm) khi đứng sát |
| Nút **Reset** (góc phải trên) | Load lại scene |

## Đường đi

1. **Phòng 1:** từ tủ đồ, nhảy lên bàn trà → bàn học → thùng carton → tới cửa ống thông gió trên tường. Click icon để mở cửa.
2. **Ống thông gió 1:** bò tới cuối ống, mở cửa sang phòng 2 (ra trên mặt bàn).
3. **Phòng 2:** bấm nút đỏ trên tường để bung 3 bậc platform → tủ đồ → kệ → bàn lớn → chui qua lỗ lưng ghế →
   các khối gỗ → tấm phủ bàn (có bẫy di chuyển) → bàn nhỏ → mở cửa ống thông gió 2.
4. **Ống thông gió 2:** đi tới cuối ống, mở cửa cuối là **hoàn thành**.

Rơi xuống sàn phòng 2 (vực) hoặc chạm bẫy gai đỏ thì **Death**.

## Cấu trúc

```
Assets/_Project/
├── Art/
│   ├── Characters/Char9/   model, texture, Animations/Char9.controller
│   ├── Environment/MapSchool/   1.fbx, 2.fbx, textures
│   └── Gameplay/Materials/   material bẫy / nút
├── Prefabs/Characters/Player.prefab
├── Scenes/Game.unity
├── Input/
└── Scripts/
    ├── Player/        PlayerController, PlayerAnimator, PlayerInputReader
    ├── Camera/        ThirdPersonCamera
    ├── Interaction/   Interactable (base), Door, PlatformButton, PlayerInteractor
    ├── Gameplay/      GameManager, ExtendablePlatform, KillZone, MovingTrap, GoalTrigger
    ├── UI/            InteractionIconUI
    └── Editor/        LevelBuilder (Tools > SE7EN > Build Level)
```

## Ghi chú kỹ thuật

- **Di chuyển:** `CharacterController`, hướng theo camera; nhảy có *coyote time* và *jump buffer* để dễ điều khiển.
- **Camera:** orbit quanh nhân vật, chỉ xoay khi giữ chuột trái **không** nằm trên UI (để click icon không làm xoay camera),
  SphereCast chống xuyên tường.
- **Tương tác:** mọi vật thể kế thừa `Interactable` (tự đăng ký vào danh sách tĩnh, không `Find` mỗi frame).
  `PlayerInteractor` chọn vật gần nhất trong tầm, `InteractionIconUI` hiện icon tại vị trí đó trên màn hình.
  Khi click: nhân vật quay về phía vật, chạy anim *Interact*, rồi mới kích hoạt.
- **Animator:** tham số `Speed` (blend tree Idle↔Run), `Grounded`, trigger `Jump`, `Interact`, `Death`
  (Death vào từ Any State, không có đường ra). `PlayerAnimator` tự bỏ qua nếu chưa có controller.
- **Dựng level:** `Tools > SE7EN > Build Level` dựng lại toàn bộ gameplay từ 2 model phòng (cửa, platform, bẫy, UI…),
  nên có thể tái tạo scene bất cứ lúc nào.

## Nguồn asset

- Model / texture: `GraphicAssets` từ repo đề bài.
- Animation: Mixamo (Adobe).
