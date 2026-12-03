# Dreamy Localization

<!-- DREAMY-QUICKSTART:START -->
## Dùng nhanh

Bản đồ API đọc từ source; xem signature tại file được dẫn trước khi gọi. Các thao tác dưới đây không thay thế hướng dẫn tích hợp hoặc bằng chứng runtime.

- [`LocalizationService.InitializeAsync`](Runtime/Services/LocalizationService.cs)
- [`LocalizationService.SetLocaleAsync`](Runtime/Services/LocalizationService.cs)
- [`LocalizationService.GetStringAsync`](Runtime/Services/LocalizationService.cs)
- [`LocalizationService.GetAssetAsync`](Runtime/Services/LocalizationService.cs)

**Asmdef:** `Dreamy.Localization.Editor`, `Dreamy.Localization.Runtime`, `Dreamy.Localization.Runtime.UI`.

**Dependency:** `com.unity.localization` ≥ 1.5.5, `com.unity.textmeshpro` ≥ 5.0.0, `com.unity.ugui` ≥ 2.0.0, `com.unity.modules.audio` ≥ 1.0.0, `com.cysharp.unitask` ≥ 2.5.10, `com.unity.nuget.newtonsoft-json` ≥ 3.2.2.

Cài dependency trước khi import sample. Khởi tạo tại composition root, truyền dependency xuống consumer; owner giải phóng subscription/tác vụ/handle khi kết thúc. Đọc README đầy đủ để chọn integration/sample đúng owner.
<!-- DREAMY-QUICKSTART:END -->

Package thuộc **Dreamy Game Studio**. JSON theo từng ngôn ngữ → Editor validate/import → Unity Localization Tables → service và component binding. Runtime sử dụng Unity Localization; không nạp thêm một database JSON song song.

Phiên bản mã nguồn: **0.2.0**. Chưa tạo tag hoặc publish release. Đây là bước minor trước 1.0 vì API async chuyển từ Task sang UniTask và service có lifecycle IDisposable. Xem [CHANGELOG](CHANGELOG.md) và [migration](Documentation~/runtime-api.md).

## Phần cập nhật theo package và phần game được tùy chỉnh

| Nơi lưu | Quyền sở hữu | Cách làm việc |
| --- | --- | --- |
| `Runtime/`, `Runtime.UI/`, `Editor/`, asmdef và manifest trong Packages/LocalPackages | Package | Giữ nguyên trong consumer để nhận cập nhật lâu dài. Sửa engine bằng thay đổi có review trong repository package, không sửa trực tiếp cache của UPM. |
| `Samples~/Production Starter` và `Samples~/Settings Integration` | Bản gốc đi kèm package | Import bằng Package Manager; không sửa bản gốc để lưu nội dung của game. |
| Bản sample đã import vào `Assets/Samples/...` rồi chuyển sang `Assets/Game/Localization` | Game | Được sửa JSON, font, font fallback/atlas, profile, prefab, adapter và code composition theo sản phẩm. Giữ `.meta` khi chuyển. Các prefab starter dùng được trong scene sản phẩm. |
| Thư mục generated của JSON Import Profile | Game, sinh từ JSON | Import lại khi đổi bản dịch. Không chỉnh table bằng tay rồi coi JSON đã cập nhật. |

“Giữ nguyên package” là ranh giới bảo trì, không phải khóa kỹ thuật. Nâng package sẽ thay code package; không tự ghi đè sample đã đưa vào Assets. Xem [quy trình tùy chỉnh và cập nhật](Documentation~/customization-and-upgrades.md).

## Cài đặt và dependencies

Unity tối thiểu khai báo: **6000.0**. Consumer mới và sandbox đã kiểm chứng bằng **6000.4.12f1**. Chưa coi đây là xác nhận toàn bộ nền tảng hoặc toàn bộ bản Unity 6.

Cài bằng Package Manager → Install package from disk → chọn `package.json`, hoặc dùng repository Git:

```text
https://github.com/Dreamy-Game-Foundation/com.dreamy.localization.git
```

Khi có tag được phát hành, pin consumer vào tag/commit đã duyệt. Hiện chưa có tag `v0.2.0`; không dùng URL tag này trước khi release thực tế.

| Dependency trong package.json | Version khai báo | Đã resolve trong sandbox |
| --- | --- | --- |
| `com.unity.localization` | 1.5.5 | 1.5.8 |
| `com.unity.textmeshpro` | 5.0.0 | 5.0.0, builtin |
| `com.unity.ugui` | 2.0.0 | 2.0.0 |
| `com.unity.modules.audio` | 1.0.0 | 1.0.0 |
| `com.cysharp.unitask` | 2.5.10 | 2.5.11 |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | 3.2.2 |

UniTask cần nguồn Git hoặc registry do game cấu hình; dependency dạng version không tự tạo registry. Sandbox dùng đường dẫn Git dưới đây; có thể pin commit đã kiểm chứng trong lock của game:

```text
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask
```

Import **TMP Essential Resources** trước khi dùng font/prefab mẫu. Không có dependency bắt buộc vào Dreamy Core, Settings, UI hoặc Audio package. Các tích hợp dùng dependency của game và sample tùy chọn.

## Cài Production Starter vào game

1. Package Manager → Dreamy Localization → Samples → **Production Starter** → Import.
2. Chuyển cả folder vào `Assets/Game/Localization` hoặc thư mục game sở hữu. Giữ tất cả `.meta`; chỉ giữ một bản sample có cùng GUID.
3. Sửa các file `Source/<locale>.json`; mặc định có en/vi/de/es/fr/id/ja/ko/pt-BR/ru/th/zh-Hans, 18 key dùng chung. Bản dịch là nội dung khởi đầu để game thay thế/review.
4. Chọn `Profiles/JsonImport.asset`: đặt table, source/fallback và output directory riêng. Mặc định table `Game`, output `Assets/Localization/Generated`. Chọn **Dreamy → Localization → Validate Selected JSON Profile**, rồi **Import Selected JSON Profile**.
5. Nếu project đã có locales/table ở nơi khác, dùng profile sở hữu chúng hoặc hợp nhất ở đúng owner; importer sẽ từ chối lấy ownership của dữ liệu ở output khác.
6. Đặt `Prefabs/LocalizationBootstrap.prefab` vào bootstrap scene và gán `Profiles/Runtime.asset`. Hoặc dùng service do GameInstaller sở hữu ở phần dưới; chọn một owner cho Unity Localization backend.
7. Đặt `Prefabs/LocalizedLabel.prefab` dưới Canvas của game; đổi key, style và fallback. Các prefab này không chứa PanelManager hay logic demo.
8. Khi đổi tên table, sửa đồng thời Import Profile, runtime preload tables và các binding.

Starter chứa Liberation Sans, **font nguồn Noto CJK SC đầy đủ**, Noto Sans Thai và TMP fallback assets. Có giấy phép đi kèm. Font CJK không bị giới hạn ở các chữ demo; game có thể thêm bản dịch. Có thể thay font/locale và tối ưu atlas/font build size theo sản phẩm. Một face CJK SC chưa thay thế thiết kế font riêng của Nhật/Hàn; xem README trong sample.

**Country Flags** là sample asset riêng với 271 PNG rounded 256 từ open-assets-hub, kèm license MIT và manifest nguồn. Tạo Settings Language Icons trong bản game và dùng công cụ Settings Integration để nối icon cho cả caption và option. Thiếu icon catalog vẫn dùng được dropdown text.

**Settings Integration** là sample riêng, chỉ import nếu game cài Dreamy Settings.

## JSON và import

Mỗi file là object UTF-8 phẳng, tên bằng locale code canonical:

```json
{
  "settings.title": "Settings",
  "demo.reward": "You received {amount} coins"
}
```

Các locale phải có cùng key; mỗi giá trị phải là string không rỗng. Khai báo `demo.reward` trong SmartKeys trước khi dùng placeholder. Validator kiểm tra duplicate properties, key thiếu/thừa, nội dung sai kiểu và selector Smart String không tương thích.

Preview không ghi asset. Apply từ chối preview đã stale, giữ shared key ID/GUID, không tự xóa orphan và gắn fallback metadata. Import cập nhật Unity Tables/Addressables trong Editor. Backup nằm ở `Library/DreamyLocalization/ImportBackups`; forced rollback/crash recovery vẫn là gate riêng. Xem [JSON workflow](Documentation~/json-workflow.md).

CSV parser/writer/validator vẫn được giữ cho tooling cũ; CSV Asset Table import và full CSV round-trip pipeline chưa được triển khai. JSON string workflow là luồng chính.

## Service trong composition root

Assembly dùng trực tiếp: `Dreamy.Localization.Runtime`, `UniTask`; UI binding thêm `Dreamy.Localization.Runtime.UI`. Không reference Editor assembly từ runtime.

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using Dreamy.Localization;

// Các field/method thuộc composition root của game.
private LocalizationService localization;

private async UniTask InstallLocalizationAsync(
    DreamyLocalizationProfile profile, CancellationToken token)
{
    localization = new LocalizationService(profile);
    await localization.InitializeAsync(token);
    bool applied = await localization.SetLocaleAsync("vi", token);
    string title = await localization.GetStringAsync(
        new LocalizationKey("Game", "settings.title"));
}

private void ReleaseLocalization()
{
    localization?.Dispose();
    localization = null;
}
```

Profile điều khiển locale mặc định/fallback, preference key, alias và preload tables. Locale thực tế lấy từ Unity Localization AvailableLocales. Thứ tự startup: saved preference → Unity selected locale → profile default → locale đầu tiên. Store mặc định là PlayerPrefs; inject `ILocalePreferenceStore` khi game sở hữu save khác.

OnDemand/Preload được hỗ trợ; Retained/ReleaseWhenUnused bị từ chối đến khi có consumer leases. Hủy một caller đang chờ initialize không hủy caller khác. Dispose hủy lifetime và tháo Unity event. UI binding có thể cập nhật trong frame sau khi locale commit. Asset lookup trả về asset mượn từ Unity database cache; không tự release handle bằng loader khác.

`DreamyLocalization` là facade tùy chọn: Configure trước khi dùng, Reset(expectedService) khi tháo owner và Dispose service riêng. Reset không dispose instance bên ngoài. `LocalizationBootstrap` làm các bước này cho service do nó tạo.

## Component cho text và asset

| Component | Target |
| --- | --- |
| `LocalizedTmpText` | TMP 3D hoặc TextMeshProUGUI đã có |
| `LocalizedUguiText` | Unity UI Text |
| `LocalizedStringEvent` | UnityEvent, không có target tự tìm |
| `LocalizedImage` | UI Image / Sprite |
| `LocalizedSpriteRenderer` | SpriteRenderer / Sprite |
| `LocalizedAudioSource` | AudioSource / AudioClip; không tự Play |

Các binding có Reset, CaptureFallback, ApplyFallback, SetFallback, SetReference, Configure, ClearReference và Refresh. Binding có target hỗ trợ SetTarget; text hỗ trợ SetArguments. Awake/OnValidate tự tìm target còn thiếu và chỉ capture fallback chưa thiết lập. Reset chủ động capture lại giá trị hiện tại, giữ key/listeners; tránh gọi Reset khi translation đang hiển thị nếu muốn giữ nội dung authored.

```csharp
using Dreamy.Localization;
using Dreamy.Localization.UI;

label.Configure(new LocalizationKey("Game", "demo.reward"),
    "Reward", new { amount = 42 });
label.SetReference("Game", "settings.title");
imageBinding.Configure(image, new LocalizationKey("Artwork", "shop.icon"), fallbackSprite);
```

Dùng setters của component khi đổi reference; gán Smart String arguments trước khi bật content. Empty/null fallback có thể là giá trị chủ đích. Disable/destroy tháo subscription; thay reference loại bỏ callback cũ. Xem [API đầy đủ](Documentation~/component-bindings.md).

## Nối vào Settings

1. Cài Dreamy Settings và import sample **Settings Feature** của package đó.
2. Import **Settings Integration** của Localization. Adapter nằm trong sample, Settings Runtime không reference Localization.
3. Mở **Dreamy → Localization → Settings Integration**. Chọn prefab Settings đã import, table và font production của game; Apply để thêm binding cho các nhãn được nhận diện.
4. Trong root, await localization initialize; tạo `LocalizationSettingsLanguageGateway(localization)` từ namespace `Dreamy.Localization.SettingsIntegration`, rồi truyền vào tham số `language` của SettingsFeatureInstaller hoặc `languageGateway` của SettingsInstaller/SettingsModel.
5. Dispose gateway trước service khi teardown. Nếu root đăng ký ServiceLocator thì unregister đúng instance do root tạo.

Không truyền gateway, không có locale khả dụng hoặc service không hỗ trợ language capability: Settings ẩn dropdown/nhãn/error và xóa option cũ. Cài Settings một mình vẫn compile và dùng được. Xem [sample integration](Samples~/Settings%20Integration/README.md) để có code composition và dependency/asmdef.

## Assemblies và cấu trúc

| Assembly | Phạm vi / trách nhiệm |
| --- | --- |
| `Dreamy.Localization.Runtime` | Keys, profile, store, matching, service/facade/bootstrap; Unity Localization/ResourceManager/UniTask |
| `Dreamy.Localization.Runtime.UI` | Sáu bindings; Runtime/Unity Localization/TMP/uGUI |
| `Dreamy.Localization.Editor` | JSON import, CSV tooling và validation; Editor-only |
| `Dreamy.Localization.Tests.EditMode` | Package CSV/JSON/component setup regressions |
| `Dreamy.Localization.SettingsIntegration` | Sample opt-in; phụ thuộc Settings Runtime và Localization Runtime |
| `Dreamy.Localization.SettingsIntegration.Editor` | Công cụ authoring sample; Editor-only |

## Nâng cấp từ 0.1.0

- Thay chữ ký trả về Task bằng UniTask trong implementation/fake/adapter của ILocalizationService; dùng AsTask() tại boundary cần Task.
- ILocalizationService thêm IDisposable; root cần dispose và tháo registration của chính nó.
- Gán CancellationToken cho initialize/switch/asset calls khi có owner. GetStringAsync giữ chữ ký params arguments.
- Không xóa CSV cũ nếu tooling đang dùng; chuyển nội dung string sang từng JSON rồi validate/import.
- Giữ prefab/scene/meta hiện có; không thay toàn bộ component chỉ để thêm Reset/setter APIs.
- Sample đã import là bản của game: diff với sample mới rồi port thay đổi cần thiết; không import đè Assets/Game.

## Kiểm chứng và giới hạn

Sandbox hiện tại: 41 EditMode và 17 PlayMode passed, 12 locale × 50 key, glyph coverage, dropdown icon/text-only, không chồng/cuộn đến cuối, persistence, Foundation static/dynamic text và scene manager-free. Consumer mới trên Unity 6000.4.12f1 đã import starter 12×18 và chạy bootstrap/label en → fr → ja khi không cài Settings. Bằng chứng và lượt regression mới nhất nằm ở `docs/evidence/localization/sandbox-flags/` (hiện tại) và `production-starter/` (consumer độc lập) của sandbox, không được đóng gói như runtime dependency.

Trong Test Runner, thêm `com.dreamy.localization` vào `testables` để hiện package EditMode tests. Host PlayMode tests thuộc sandbox, không thuộc package sample. `TestProject~` là fixture lịch sử; lock/dependency source của nó chưa được refresh cho 0.2.0. Consumer mới cần nguồn UniTask phù hợp như hướng dẫn cài đặt.

Chưa xác nhận player/mobile build, device/landscape, forced import rollback, toàn bộ backend retry/store failure, real Asset Table failure/release, retained leases, global persistent-variable adapter, RTL/shaping đầy đủ hoặc bản dịch được native review. SmartFormatter opt-in tái tạo Unity defaults **sau** backend initialization để xử lý cold reload đã quan sát; để tắt nếu game dùng custom formatter extensions.

## Tài liệu

- [JSON workflow](Documentation~/json-workflow.md)
- [Runtime API và lifecycle](Documentation~/runtime-api.md)
- [Component bindings](Documentation~/component-bindings.md)
- [Tùy chỉnh sample và cập nhật lâu dài](Documentation~/customization-and-upgrades.md)
- [CSV schema cũ](Documentation~/csv-schema.md)
- [Changelog](CHANGELOG.md) · [License](LICENSE.md)
