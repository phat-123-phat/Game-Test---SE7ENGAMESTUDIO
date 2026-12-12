# Checklist bài test Unity – SE7ENGAMESTUDIO

Cột **Claude** = Claude đã làm & tự kiểm tra. Cột **Bạn** = bạn tự chơi thử xác nhận.
Đánh dấu bằng cách đổi `[ ]` thành `[x]`.

| # | Hạng mục | Claude | Bạn | Ghi chú |
|---|---|:---:|:---:|---|
| **0** | **Chuẩn bị** | | | |
| 0.1 | Tải repo đúng cách (git clone + LFS), asset không lỗi đỏ | [x] | [ ] | `D:\Dowload\unitybasetest-lfs` |
| 0.2 | Tổ chức thư mục `Assets/_Project/...` | [x] | [ ] | |
| 0.3 | Scene chính `Game.unity` trong Build Settings | [x] | [ ] | |
| **1** | **Map** | | | |
| 1.1 | Đặt phòng 1.fbx + 2.fbx kết nối với nhau qua ống thông gió | [x] | [ ] | |
| 1.2 | Collider cho map (đi, đứng, va chạm được) | [x] | [ ] | |
| 1.3 | Ánh sáng / material hiển thị đúng texture | [x] | [ ] | |
| **2** | **Nhân vật Char9** | | | |
| 2.1 | Char9 đúng tỉ lệ với map, xuất phát cạnh tủ đồ phòng 1 | [x] | [ ] | |
| 2.2 | Di chuyển WASD theo hướng camera | [x] | [ ] | Code xong; cần bạn chơi thử cảm giác |
| 2.3 | Nhảy bằng Space | [x] | [ ] | Nhảy cao 2.4, có coyote time |
| 2.4 | Animator Controller: Idle/Run (Speed), Jump, Interact, Death | [x] | [ ] | Khung sẵn, **bạn thêm clip sau** |
| 2.5 | Gắn clip anim Mixamo vào Animator | — | [ ] | Phần của bạn |
| **3** | **Camera** | | | |
| 3.1 | Camera góc nhìn thứ 3 luôn follow nhân vật | [x] | [ ] | |
| 3.2 | Giữ chuột trái + kéo để xoay camera | [x] | [ ] | |
| 3.3 | Camera không xuyên tường | [x] | [ ] | Điểm cộng |
| **4** | **Tương tác** | | | |
| 4.1 | Đứng cạnh vật tương tác → hiện UI icon | [x] | [ ] | |
| 4.2 | Click chuột trái vào icon → tương tác (chạy anim Interact) | [x] | [ ] | |
| 4.3 | Cửa ống thông gió đóng sẵn, phải đến sát mới mở được | [x] | [ ] | |
| 4.4 | Phòng 2: platform thu gọn, bấm nút → bung ra | [x] | [ ] | |
| 4.5 | Đi qua các platform để vượt phòng 2 | [x] | [ ] | Đã kiểm tra độ cao/khoảng cách bằng raycast; cần bạn chơi thử từ đầu tới cuối |
| **5** | **Death / Reset / Đích** | | | |
| 5.1 | Chạm bẫy → Death | [x] | [ ] | 2 bãi gai đỏ + 1 thanh gai chạy qua lại |
| 5.2 | Rơi xuống vực phòng 2 → Death | [x] | [ ] | |
| 5.3 | Nút "Reset" → load lại scene | [x] | [ ] | |
| 5.4 | Đến cuối ống thông gió phòng 2 → hoàn thành | [x] | [ ] | |
| **6** | **Nộp bài** | | | |
| 6.1 | README (điều khiển, cấu trúc, nguồn asset) | [x] | [ ] | |
| 6.2 | `.gitignore` Unity + `.gitattributes` LFS | [x] | [ ] | |
| 6.3 | Bản build Windows | [x] | [ ] | Builds/Windows/Char9Escape.exe |
| 6.4 | Push lên git cá nhân | — | [ ] | Cần tài khoản của bạn |
| 6.5 | Gửi mail link git + build tới hcns@se7engamestudio.com | — | [ ] | Bạn tự gửi |
| **7** | **Đồ hoạ / cảm giác kiểu Roblox** | | | |
| 7.1 | Tốc độ 6.7, nhảy 2.8 (≈ tỉ lệ WalkSpeed 16 / JumpHeight 7.2 của Roblox) | [x] | [ ] | Chỉnh trên Player nếu muốn |
| 7.2 | Camera FOV 70, pitch 18°, tâm ngắm ở đầu, khoảng cách ≈ 2.6 lần chiều cao | [x] | [ ] | |
| 7.3 | Nắng ấm + ambient trời/đất, bóng mềm 4096, SSAO | [x] | [ ] | |
| 7.4 | Hậu kỳ: Tonemapping Neutral, tăng saturation/contrast, Bloom nhẹ, Vignette, SMAA | [x] | [ ] | `Settings/GamePostProcess.asset` |

## Việc còn lại cho bạn
- Gắn 5 clip Mixamo vào `Art/Characters/Char9/Animations/Char9.controller` (Locomotion blend tree: Idle ở 0, Run ở 1; state Jump, Interact, Death), đặt Rig = Humanoid cho Char9 và các file anim.
- Chơi thử trọn màn trong bản build, chỉnh `jumpHeight` / `moveSpeed` trên Player nếu thấy khó.
- Trước khi nộp có thể gỡ gói `com.coplaydev.unity-mcp` khỏi `Packages/manifest.json` (chỉ dùng cho Claude, người chấm không cần).
- Tạo repo trên GitHub, `git remote add origin <url>` rồi `git push -u origin main`.
- Nén thư mục `Builds/Windows` thành zip để gửi.
