# TURBO RUSH – Game đua xe Unity (đồ án môn học)

Toàn bộ game được sinh bằng code C#: đường đua, xe, AI, HUD, minimap, âm thanh, menu. **Không cần import asset nào** để chạy.

## 1. Yêu cầu
- Unity Hub + Unity **2021.3 LTS trở lên** (khuyến nghị Unity 6 hoặc 2022.3 LTS)
- Khi tạo project chọn template **3D (URP)** / **Universal 3D** để có đồ họa đẹp nhất (bloom, tonemapping, vignette, motion blur). Template 3D thường vẫn chạy, chỉ thiếu hậu kỳ.

## 2. Cài đặt (5 bước)
1. Unity Hub → **New project** → 3D (URP) → đặt tên → Create.
2. Copy thư mục `Assets/Scripts` và `Assets/Editor` trong file zip vào thư mục `Assets` của project.
3. Chờ Unity compile xong. Trên menu bar xuất hiện menu **Racing**.
4. Bấm **Racing → 1. Create Scenes + Build Settings** (tự tạo scene `MainMenu`, `Race` và thêm vào Build Settings).
5. Mở scene `MainMenu` → bấm **Play**.
   - Nếu Console báo lỗi `InvalidOperationException ... Input System`: bấm **Racing → 2. Fix Input**, rồi **khởi động lại Unity** (hoặc vào Project Settings → Player → Active Input Handling = *Both*).

(Cách thủ công: tạo 2 scene trống tên `MainMenu` và `Race`, thêm GameObject rỗng gắn `MainMenu` / `RaceBootstrap`, đưa cả hai vào File → Build Settings.)

## 3. Điều khiển
| Phím | Chức năng |
|---|---|
| W / ↑ , S / ↓ | Ga / phanh – lùi |
| A D / ← → | Lái |
| Space | Phanh tay (drift) |
| Left Shift | Nitro |
| C | Đổi camera (đuổi gần / xa / buồng lái) |
| R | Đặt xe lại lên đường (checkpoint gần nhất) |
| Esc | Tạm dừng |

## 4. Tính năng
- Vật lý xe WheelCollider: lực kéo (RWD/FWD/AWD), phanh, phanh tay drift, downforce, anti-roll, steer-helper, giảm bám khi ra cỏ, lật xe tự respawn.
- Hộp số 6 cấp giả lập + vòng tua; âm thanh động cơ / trượt bánh / nitro / va chạm sinh bằng code.
- Nitro (thanh nitro tự hồi), lửa ống xả, FOV tăng tốc, rung camera.
- Vệt phanh, khói drift, bụi khi ra cỏ.
- 3 đường đua sinh thủ tục (khác hình dạng + khác thời tiết/ánh sáng): mặt đường có vạch kẻ, gờ đỏ-trắng, tường chắn, cỏ, đồi chân trời, cây, khán đài, cổng Start/Finish.
- Cuộc đua: đếm ngược 3-2-1-GO, checkpoint theo thứ tự (chống đi tắt), đếm vòng, thời gian từng vòng, vòng nhanh nhất, **kỷ lục lưu PlayerPrefs**, xếp hạng realtime, cảnh báo đi ngược chiều.
- AI: bám waypoint, nhìn trước để vào cua, tránh xe phía trước, dùng nitro, tự thoát kẹt, 3 độ khó.
- HUD: tốc độ, số, RPM, nitro, vòng, thời gian, hạng, bảng xếp hạng, **minimap** xoay theo xe, popup hoàn thành vòng, bảng kết quả cuối cuộc đua.
- Menu chính: xe xoay 3D, chọn đường đua / màu xe / số vòng / số đối thủ / độ khó. Menu Pause (Resume / Restart / Main Menu).

## 5. Cấu trúc code (dùng cho báo cáo)
| Nhóm | File |
|---|---|
| Điều khiển xe | `CarController` (vật lý), `CarBuilder` (dựng xe), `WheelEffects`, `EngineAudio`, `CameraFollow` |
| Đua & luật chơi | `RaceManager` (trạng thái, xếp hạng), `RacerProgress` (vòng/checkpoint/respawn), `Checkpoint`, `WaypointCircuit` |
| AI | `AIDriver` |
| Màn chơi | `ProceduralTrack` (sinh đường), `RaceBootstrap` (dựng scene), `Surface` (loại mặt đường) |
| Giao diện | `UIKit`, `RaceHUD`, `MainMenu` |
| Tiện ích | `GameSettings` (PlayerPrefs), `MaterialUtil` (material/texture procedural), `PostFX` |
| Editor | `Editor/RacingSetupMenu` |

Luồng chạy: `MainMenu` → lưu `GameSettings` → load `Race` → `RaceBootstrap.Awake()` dựng môi trường → `ProceduralTrack.Build()` → spawn xe (`CarBuilder`) + `RacerProgress` + `AIDriver` → `RaceHUD` → `RaceManager.StartRace()`.

## 6. Tinh chỉnh nhanh
- Xe nhanh/chậm: `CarController.motorTorque`, `maxSpeedKmh`.
- Xe trượt/bám: `sidewaysGrip`, `forwardGrip`, `handbrakeGripFactor`.
- Kích thước/độ dài đường: `ProceduralTrack.width`, `sampleCount`; bán kính trong `Generate()`.
- Số lượng cây: `treeCount`. AI mạnh/yếu: `baseSkill` trong `RaceBootstrap`.

## 7. Nâng cấp đồ họa (ăn điểm)
- Thay xe: tải model xe miễn phí (Sketchfab CC0, Kenney, Unity Asset Store “Free”), gắn `CarController` và kéo 4 WheelCollider + 4 mesh bánh vào các ô tương ứng. Sửa `RaceBootstrap` để Instantiate prefab thay vì `CarBuilder.Build`.
- Thay cây/nhà/khán đài bằng asset thật; thêm skybox HDRI; dùng URP Volume để chỉnh hậu kỳ trong `PostFX.cs`.
- Thêm nhạc nền bằng AudioSource trong `RaceBootstrap`.

## 8. Ý tưởng mở rộng cho đồ án
Đường có dốc/đồi (nâng y của `centers`), thời tiết mưa, chế độ Time Trial + ghost car, garage nâng cấp xe, multiplayer LAN (Netcode for GameObjects), hỗ trợ tay cầm (Input System), item (tên lửa/khiên).

## 9. Lỗi thường gặp
- **Xe không chạy / Console lỗi Input**: xem bước 5 (Active Input Handling = Both).
- **Màu hồng (pink)**: material không khớp pipeline; code đã tự chọn shader theo URP/Built-in, nếu vẫn lỗi hãy Edit → Render Pipeline → Upgrade Project Materials.
- **Skybox xám**: thêm shader `Skybox/Procedural` vào Project Settings → Graphics → Always Included Shaders (chỉ cần khi build).
- **Xe lật liên tục**: giảm `maxSteerAngle`, tăng `downforce`/`antiRoll`, hoặc hạ `centerOfMass.y`.
- **Menu → Play báo không tìm thấy scene Race**: chạy lại *Racing → 1. Create Scenes*.
