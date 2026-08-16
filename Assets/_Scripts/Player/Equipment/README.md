# Equipment System Usage

## Mục đích
Hệ thống này quản lý trang bị theo hướng data-driven:
- Mỗi món đồ là một `ScriptableObject`
- Bonus stat được tách ra thành `PlayerStatModifierSet`
- Runtime equip/unequip được điều phối bởi `PlayerEquipment`

Phạm vi hiện tại:
- Có gameplay core `equip/unequip + cộng/trừ stat`
- Chưa bao gồm UI, visual SPUM, save/load

## Cấu trúc chính

### Data
- `EquipmentItemDefinition`
  - Data của 1 món trang bị
  - Chứa `itemId`, `displayName`, `slotType`, `statModifierSet`, `visualSprite`
- `EquipmentCatalog`
  - Chứa danh sách toàn bộ item
  - Dùng để lookup item theo `itemId`

### Runtime
- `PlayerEquipment`
  - API chính để equip/unequip
- `EquipmentLoadout`
  - Giữ trạng thái item đang mặc theo slot
- `EquipmentStatApplier`
  - Apply/remove modifier vào `PlayerStats`
- `EquipmentSourceIdFactory`
  - Sinh `sourceId` ổn định theo format `equipment:{slot}:{itemId}`

## Các slot hiện có
`EquipmentSlotType` hiện hỗ trợ:
- `Pant`
- `Helmet`
- `Armor`
- `Weapon`
- `Back`

## Cách tạo dữ liệu mặc định
Project đã có tool generate sẵn từ bảng seed data.

### Bước 1: Generate asset
Trong Unity, mở menu:

`Tools > Equipment > Generate Default Equipment Assets`

Tool sẽ tự tạo:
- `Assets/_SO/Equipment/EquipmentCatalog.asset`
- `Assets/_SO/Equipment/Items/*.asset`
- `Assets/_SO/Equipment/ModifierSets/*_Modifiers.asset`

### Bước 2: Kiểm tra catalog
Mở file:
- `Assets/_SO/Equipment/EquipmentCatalog.asset`

Catalog này sẽ chứa toàn bộ item mặc định như:
- `Foot_1`
- `Helmet_1`
- `Armor_1`
- `Axe_1`
- `BowBack_1`
- ...

## Cách gắn lên Player

### Yêu cầu
GameObject player cần có:
- `PlayerStats`
- `PlayerEquipment`

`PlayerEquipment` có `[RequireComponent(typeof(PlayerStats))]` nên luôn đi cùng `PlayerStats`.

### Thiết lập
1. Chọn Player trong scene
2. Add component `PlayerEquipment`
3. Nếu cần, drag reference `PlayerStats` vào field `playerStats`
   - Nếu để trống, script sẽ tự lấy bằng `GetComponent<PlayerStats>()`

## API sử dụng runtime

### Equip item
Dùng `PlayerEquipment.Equip(itemDefinition)`

```csharp
using UnityEngine;

public sealed class EquipmentDebugExample : MonoBehaviour
{
    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private EquipmentItemDefinition item;

    public void EquipItem()
    {
        playerEquipment.Equip(item);
    }
}
```

### Unequip theo slot
Dùng `PlayerEquipment.Unequip(slotType)`

```csharp
using UnityEngine;

public sealed class EquipmentUnequipExample : MonoBehaviour
{
    [SerializeField] private PlayerEquipment playerEquipment;

    public void RemoveWeapon()
    {
        playerEquipment.Unequip(EquipmentSlotType.Weapon);
    }
}
```

### Lấy item đang mặc
```csharp
EquipmentItemDefinition currentWeapon = playerEquipment.GetEquippedItem(EquipmentSlotType.Weapon);
```

### Kiểm tra item đã được equip chưa
```csharp
bool isEquipped = playerEquipment.IsEquipped("Sword_1");
```

## Event có sẵn
`PlayerEquipment` expose 3 event:
- `OnItemEquipped`
- `OnItemUnequipped`
- `OnLoadoutChanged`

Ví dụ subscribe:

```csharp
using UnityEngine;

public sealed class EquipmentListenerExample : MonoBehaviour
{
    [SerializeField] private PlayerEquipment playerEquipment;

    private void OnEnable()
    {
        playerEquipment.OnLoadoutChanged += HandleLoadoutChanged;
    }

    private void OnDisable()
    {
        playerEquipment.OnLoadoutChanged -= HandleLoadoutChanged;
    }

    private void HandleLoadoutChanged()
    {
        Debug.Log("Equipment changed.");
    }
}
```

## Cách thêm item mới

### Cách 1: Tạo thủ công trong Inspector
1. Tạo `PlayerStatModifierSet`
   - Create menu: `Game/Player/Stat Modifier Set`
2. Thêm các modifier stat cần thiết
3. Tạo `EquipmentItemDefinition`
   - Create menu: `Game/Player/Equipment Item`
4. Điền:
   - `itemId`
   - `displayName`
   - `slotType`
   - `statModifierSet`
   - `visualSprite`
5. Kéo sprite icon/ảnh đại diện của món đồ vào `visualSprite`
6. Thêm item đó vào `EquipmentCatalog`

### Cách 2: Thêm vào seed mặc định
Nếu muốn item được auto-generate cùng hệ thống seed:
1. Mở `EquipmentSeedCatalog.cs`
2. Thêm một `EquipmentSeedDefinition` mới vào `DefaultItems`
3. Chạy lại menu:
   - `Tools > Equipment > Generate Default Equipment Assets`

## Quy ước stat phần trăm
Hệ thống runtime hiện dùng giá trị thập phân cho percent:
- `25%` => `0.25`
- `10%` => `0.10`
- `-5%` => `-0.05`

Trong `EquipmentSeedCatalog`, bạn được nhập theo kiểu dễ đọc:
- `CreatePercent(..., 25f)`
- `CreatePercent(..., -5f)`

Seeder sẽ tự convert về dạng runtime đúng.

## Quy tắc hoạt động khi equip
- Nếu slot đang có item cũ, item cũ sẽ bị remove modifier trước
- Sau đó item mới mới được apply modifier
- Nếu equip lại đúng cùng object item đang mặc, hệ thống sẽ bỏ qua
- Mỗi item dùng `sourceId` riêng nên remove stat an toàn theo từng món

## Trường hình ảnh visual
- `EquipmentItemDefinition` đã có field `visualSprite`
- Field này dùng cho:
  - icon trong inventory
  - ảnh preview trong tooltip/panel equipment
  - dữ liệu visual 2D đơn giản cho UI
- Field này chưa tự apply vào nhân vật; nó là data để UI/visual layer dùng sau

## Lưu ý khi mở rộng
- Nếu sau này có visual SPUM, hãy để visual subscribe event từ `PlayerEquipment`, không nhét vào core equip logic
- Nếu có UI inventory, UI chỉ nên gọi `Equip()` và `Unequip()`, không tự sửa stat
- Nếu cần nhiều slot weapon/ring trong tương lai, hãy mở rộng `EquipmentSlotType` thay vì sửa hack trong logic hiện tại

## File quan trọng nên đọc
- `Assets/_Scripts/Player/Equipment/PlayerEquipment.cs`
- `Assets/_Scripts/Player/Equipment/EquipmentItemDefinition.cs`
- `Assets/_Scripts/Player/Equipment/EquipmentCatalog.cs`
- `Assets/_Scripts/Player/Equipment/EquipmentSeedCatalog.cs`
- `Assets/_Scripts/Player/Equipment/Editor/EquipmentCatalogSeeder.cs`
