# VnText

[![CI](https://github.com/thanhan92f1/vntext-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/thanhan92f1/vntext-dotnet/actions/workflows/ci.yml)

Vietnamese text and identifier utilities for .NET. One small library, no dependencies,
targets `net8.0` and `netstandard2.0`, trimming and Native AOT friendly.

| Area | What you get |
| --- | --- |
| ASCII folding | `RemoveDiacritics` that also maps `đ`/`Đ` (Unicode decomposition does not), URL slugs |
| Normalisation | NFD / mixed input → NFC, NFC → NFD, old-style ↔ new-style tone marks (`hòa` ↔ `hoà`) |
| Sorting | `VietnameseComparer`: a ă â b c d đ e ê … order, tones as secondary key |
| Numbers | Integers and VND amounts in words, `linh`/`lẻ` and `nghìn`/`ngàn` dialect options |
| Names | Split into họ / tên đệm / tên, title-case including Vietnamese capitals |
| Validators | Tax code (MST) check digit, 12-digit citizen ID structure, mobile numbers with +84 |

All Vietnamese-specific logic uses built-in tables rather than ICU, so results are the same on
Windows, Linux, macOS, in `InvariantGlobalization` mode and in AOT-compiled apps.

## Why

`string.Normalize(FormD)` plus "drop the combining marks" is the usual trick for removing
accents, but it leaves `đ` untouched, depends on ICU being present and does nothing about the
other everyday problems of Vietnamese text: two competing tone-mark conventions, NFD input from
macOS and old software, sort orders that put `Đ` after `Z`, and invoices that need amounts
spelled out. VnText collects those pieces, with tests for the edge cases.

## Install

The package is built by CI and attached to each
[GitHub release](https://github.com/thanhan92f1/vntext-dotnet/releases) as `VnText.<version>.nupkg`
(with a `.snupkg` symbol package and `SHA256SUMS`). It is not published on nuget.org.

```sh
# after downloading the release assets into ./packages
cd packages && sha256sum -c SHA256SUMS && cd ..
dotnet nuget add source "$PWD/packages" --name local-vntext
dotnet add package VnText --version 0.1.1
```

Or reference the project directly: `dotnet add reference path/to/src/VnText/VnText.csproj`.

## Usage

```csharp
using VnText;
```

### Diacritics and slugs

```csharp
VietnameseText.RemoveDiacritics("Đường Lê Lợi, Quận 1");   // "Duong Le Loi, Quan 1"
VietnameseText.RemoveDiacritics("Tie\u0302\u0301ng Vie\u0323\u0302t"); // NFD input → "Tieng Viet"

VietnameseText.ToSlug("Cộng hoà Xã hội Chủ nghĩa Việt Nam");
// "cong-hoa-xa-hoi-chu-nghia-viet-nam"
VietnameseText.ToSlug("Hà Nội mùa thu", new SlugOptions { MaxLength = 7 });   // "ha-noi"
VietnameseText.ToSlug("Phở bò", new SlugOptions { Separator = "_" });          // "pho_bo"
```

### Unicode and tone-mark normalisation

```csharp
VietnameseNormalizer.Compose("Vie\u0323\u0302t");   // "Việt" (precomposed, NFC)
VietnameseNormalizer.Decompose("Việt");             // "Vie\u0323\u0302t" (NFD)

VietnameseNormalizer.NormalizeToneMarks("Hòa Bình, thủy, khỏe", ToneMarkStyle.Modern);
// "Hoà Bình, thuỷ, khoẻ"
VietnameseNormalizer.NormalizeToneMarks("Hoà Bình, thuỷ, khoẻ", ToneMarkStyle.Traditional);
// "Hòa Bình, thủy, khỏe"
VietnameseNormalizer.NormalizeToneMarks("hòan", ToneMarkStyle.Traditional);  // "hoàn" (typo fixed)
```

`Traditional` is the old style (mark on the first vowel of open `oa`, `oe`, `uy`); `Modern` is the
new style (mark on the main vowel). Syllables with a final consonant (`hoàn`, `thuyền`) and
syllables starting with `qu`/`gi` (`quý`, `giữa`) are the same in both styles. Words that do not
parse as a Vietnamese syllable are left alone.

Run `NormalizeToneMarks` (or at least `Compose`) on user input before storing or comparing it,
otherwise `hoà` typed on one keyboard will not match `hòa` typed on another.

### Sorting

```csharp
var names = new[] { "Đạt", "Dũng", "Ân", "Anh", "Ăn", "Yến" };
Array.Sort(names, VietnameseComparer.Default);
// Anh, Ăn, Ân, Dũng, Đạt, Yến   (ordinal sort would put Đạt last)

var sorted = people.OrderBy(p => p.GivenName, VietnameseComparer.IgnoreCase);

var textbook = new VietnameseComparer(ignoreCase: false, VietnameseToneOrder.Textbook);
```

Levels: base letters → tone marks (dictionary order `a à ả ã á ạ` by default, or textbook order
`a á à ả ã ạ`) → case (lower first) → ordinal tie-break. NFC and NFD forms compare equal.

### Numbers and money

```csharp
NumberToWords.Convert(105);             // "một trăm linh năm"
NumberToWords.Convert(21);              // "hai mươi mốt"
NumberToWords.Convert(1_000_005);       // "một triệu không trăm linh năm"
NumberToWords.Convert(1_000_000_000);   // "một tỷ"
NumberToWords.Convert(-15);             // "âm mười lăm"

NumberToWords.ConvertVnd(105_000);      // "một trăm linh năm nghìn đồng"
NumberToWords.ConvertVnd(105_000, new NumberWordsOptions
{
    ZeroTens = ZeroTensWord.Le,       // "lẻ" instead of "linh"
    Thousand = ThousandWord.Ngan,     // "ngàn" instead of "nghìn"
    Capitalize = true,
});                                    // "Một trăm lẻ năm ngàn đồng"
```

Rules covered: `mười` vs `mươi`, `mốt` (21) vs `một` (11), `lăm` (15, 25) vs `năm` (5, 105),
`tư` (24, optional) vs `bốn` (14, 104), "không trăm" inside larger numbers, skipped zero groups
and `tỷ` grouping for very large values (5 003 000 000 000 = "năm nghìn không trăm linh ba tỷ").
Works for the full `long` and `ulong` range.

### Names

```csharp
var name = VietnameseName.Parse("  nguyễn   thị minh KHAI ");
name.FamilyName;   // "Nguyễn"
name.MiddleName;   // "Thị Minh"
name.GivenName;    // "Khai"
name.FullName;     // "Nguyễn Thị Minh Khai"

VietnameseName.Parse("Âu Dương Phong").FamilyName;   // "Âu Dương" (known compound family name)
VietnameseName.ToTitleCase("ĐỖ đức ĐẠT");            // "Đỗ Đức Đạt"
```

Add your own compound family names with `NameParseOptions.AdditionalCompoundFamilyNames`.

### Validators

```csharp
TaxCode.IsValid("0300000000");                 // true: 10 digits, mod-11 check digit
TaxCode.IsValid("0300000000-001");             // true: branch / dependent unit
TaxCode.ComputeCheckDigit("123456789");        // 3

if (CitizenId.TryParse("079301000001", out var id))
{
    // id.ProvinceCode "079", id.ProvinceName "Hồ Chí Minh", id.Gender Female, id.BirthYear 2001
}

VietnamesePhone.ToE164("0912 345 678");        // "+84912345678"
VietnamesePhone.ToNational("+84 912 345 678"); // "0912345678"
VietnamesePhone.TryParse("0981234567", out var phone);   // phone.Carrier == MobileCarrier.Viettel
VietnamesePhone.ToNational("0120 123 4567", convertLegacyPrefixes: true); // "0701234567"
```

The numbers above are synthetic examples, not real people or companies.

## Limitations

1. **Phone prefixes change over time.** The prefix table reflects allocations known at release
   time and reports the network a prefix was *allocated* to. Mobile number portability means the
   subscriber may now be on another network. Landlines and special numbers are not accepted.
2. **ID checks are structural only.** Citizen IDs have no check digit; a number that passes is
   well-formed (known province code, sex/century digit, birth year not in the future) but may never
   have been issued. The province codes are the 63 codes assigned before the 2025 province mergers;
   existing numbers keep their original code. The old 9-digit identity card (CMND) is not supported.
3. **Tax codes** are checked for format and check digit only, not against the tax authority's
   registry. Since mid-2025 individuals may use their 12-digit personal ID as tax code; validate
   those with `CitizenId`.
4. **Names** are split by position. Western-order names and multi-word given names cannot be
   detected, and the compound family-name list is deliberately short to avoid false positives.
5. **Sorting** treats digraphs (`ch`, `ng`, `nh`, …) as separate letters and compares digits
   character by character, not numerically.
6. **Tone-mark normalisation** only changes words that look like one Vietnamese syllable with
   exactly one tone mark; loanwords and abbreviations are kept as written.

## Data sources

The built-in tables were checked against public sources on 2026-12-28:

| Table | Source |
| --- | --- |
| Citizen ID province codes (63) and century/sex digit | Phụ lục I and Điều 7 of Thông tư 07/2016/TT-BCA (kept by Thông tư 59/2021/TT-BCA), as republished by the Government portal ([xaydungchinhsach.chinhphu.vn](https://xaydungchinhsach.chinhphu.vn/cach-nho-12-so-can-cuoc-cong-dan-gan-chip-cuc-de-119220914161814354.htm)) and [Báo Quốc tế](https://baoquocte.vn/tra-cuu-ma-63-tinh-thanh-tren-the-can-cuoc-cong-dan-232141.html). The Government page prints Bắc Giang as 023; Báo Quốc tế and Wikipedia give 024, which is used. |
| Mobile prefixes and carriers | English Wikipedia, [Telephone numbers in Vietnam](https://en.wikipedia.org/wiki/Telephone_numbers_in_Vietnam), mobile table |
| 2018 conversion of 11-digit numbers | VietnamNet, [Bảng tổng hợp đổi 11 số thành 10 số các nhà mạng](https://vietnamnet.vn/bang-tong-hop-doi-11-so-thanh-10-so-cac-nha-mang-i375066.html) |
| Tax code check digit | Weights 31, 29, 23, 19, 17, 13, 7, 5, 3 and N10 = 10 − (sum mod 11), as described by the public checker at [chogia.vn](https://chogia.vn/ma-so-thue/cong-cu/kiem-tra-mst); N1–N10 layout from Thông tư 10/2006/TT-BTC ([caselaw.vn](https://caselaw.vn/van-ban-phap-luat/271216-thong-tu-10-2006-tt-btc-huong-dan-thi-hanh-quyet-dinh-75-1998-qd-ttg-quy-dinh-ve-ma-so-doi-tuong-nop-thue-do-bo-tai-chinh-ban-hanh)). Treating a remainder of 0 (check digit 10) as invalid is this library's choice; no source found covers it. |

The original circular texts on legal databases were not reachable for automated reading, so the
tables rely on these republications. Corrections with a better source are welcome.

## Related

For PHP / Laravel projects, the sibling package
[laravel-vietnam-toolkit](https://github.com/thanhan92f1/laravel-vietnam-toolkit) covers
overlapping ground (tax codes, citizen IDs, phone numbers, VND in words). VnText is an independent
.NET implementation, not a port.

## Tóm tắt (Tiếng Việt)

VnText là thư viện .NET (net8.0 và netstandard2.0, không phụ thuộc gói nào, tương thích AOT) để xử
lý văn bản tiếng Việt:

1. Bỏ dấu (kể cả `đ`/`Đ`) và tạo slug cho URL.
2. Chuẩn hoá Unicode (dựng sẵn NFC / tổ hợp NFD) và vị trí dấu thanh kiểu cũ ↔ kiểu mới
   (`hòa` ↔ `hoà`, `thủy` ↔ `thuỷ`), sửa cả lỗi đặt dấu sai như `hòan` → `hoàn`.
3. So sánh, sắp xếp theo bảng chữ cái tiếng Việt (a ă â b c d đ e ê …), dấu thanh là khoá phụ.
4. Đọc số thành chữ và số tiền VNĐ ("một trăm linh năm nghìn đồng"), tuỳ chọn "lẻ"/"ngàn".
5. Tách họ, tên đệm, tên và viết hoa chữ cái đầu tên người.
6. Kiểm tra mã số thuế (10/13 số, chữ số kiểm tra mod 11), số định danh cá nhân 12 số (mã tỉnh,
   giới tính, năm sinh) và số di động (đầu số 10 số, chuẩn hoá +84).

Lưu ý: đầu số di động có thể thay đổi theo thời gian; kiểm tra CCCD/MST chỉ là kiểm tra cấu trúc,
không xác nhận số đó đã thực sự được cấp.

## License

[MIT](LICENSE)
