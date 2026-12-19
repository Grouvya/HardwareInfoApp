# Microsoft Store Submission Guide — Hardware Info — PC Specs

Everything you need to publish and update **Hardware Info — PC Specs** on the Microsoft Store via **Partner Center** (`https://partner.microsoft.com/dashboard`).

---

## Configured Product Identity (Done)
These values are already saved in `store/store-config.json` and baked into `store/HardwareInfo_Store_1.0.0.0_x64.msix`:

- **Reserved Display Name:** `Hardware Info — PC Specs` *(uses UTF-8 em-dash `—`, `U+2014` — must match Partner Center exactly)*
- **Package/Identity/Name:** `Grouvya.HardwareInfoPCSpecs`
- **Package/Identity/Publisher:** `CN=BE024639-01CB-457F-9A1F-38111A283733`
- **Publisher Display Name:** `Grouvya!`
- **Package Family Name (PFN):** `Grouvya.HardwareInfoPCSpecs_yft6yp3ff7gj4`
- **Store ID:** `9NRX540KKJLP`

---

## Remaining Steps to Submit v1.0.0.0

### 1. Upload the Store MSIX Package
In Partner Center → **Packages**, upload:
- `store\HardwareInfo_Store_1.0.0.0_x64.msix`

*(Microsoft Store signs the package automatically during certification—no paid EV certificate is needed.)*

### 2. Host Your Privacy Policy URL
Microsoft Store requires a public HTTPS URL for your privacy policy:
1. Upload `store/privacy-policy.html` to **GitHub Pages**, **Cloudflare Pages**, **Netlify**, or your own website.
2. Paste that public `https://...` URL into **Properties → Privacy policy URL** (and **Store listings → Privacy policy URL**).

### 3. Complete Partner Center Sections
- **Properties:**
  - Category: `Utilities & tools` → Subcategory: `System utilities`
  - Privacy Policy URL: your hosted `privacy-policy.html` link
- **Age ratings:** Complete the IARC questionnaire (answer **No** to all restricted content questions → `Everyone / PEGI 3`).
- **Pricing and availability:** Free, all markets (or your preferred markets).
- **Store listings → English (United States):**
  - Copy/paste the description, features, keywords, and release notes from `store/STORE_LISTING.md`.
  - **Desktop Screenshots (Required — at least 1):** Open `HardwareInfo.exe` (keep **Privacy: On** so serial numbers and IP/MAC addresses stay hidden), capture 2–3 screenshots (`Win + Shift + S` or `Alt + PrintScreen`), and upload them.
  - **Store Logos & Promotional Art** (ready in `store/listing-assets/`):
    - `StoreLogo_300x300.png` (1:1 Store logo)
    - `BoxArt_1080x1080.png` (1:1 Box art)
    - `PosterArt_720x1080.png` (2:3 Poster art)
    - `HeroArt_1920x1080.png` (16:9 Promotional / Hero art)
- **Submission options → Notes for certification:**
  - Paste the **`runFullTrust` justification block** from `store/STORE_LISTING.md`.

### 4. Submit for Certification
Click **Submit to the Store**. Certification for MSIX apps typically completes within 24–72 hours.

---

## Policy Notes
- **`runFullTrust` Capability:** Because this is a Desktop Bridge WPF app using read-only WMI and Registry queries, reviewers always check **Notes for certification** to verify why `runFullTrust` is required. The template in `STORE_LISTING.md` covers this.
- **External Donation Link (Policy 10.8.7):** Voluntary donation links that do not unlock app features are generally allowed in free utility apps, though a reviewer may occasionally ask for clarification. If flagged, clarify it is a voluntary tip that unlocks no features (or remove it for Store builds).
- **DisplayName Encoding:** `Package/Properties/DisplayName` in `AppxManifest.xml` must match your reserved Store name character-for-character (including the em-dash `—`). `build-store-msix.ps1` reads and writes UTF-8 without BOM to preserve it accurately.

---

## Publishing Future Updates
1. Increment `"version"` in `store/store-config.json` (e.g., `"1.0.1.0"` — Store requires a strictly higher 4-part version).
2. Rebuild the Store MSIX:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build-store-msix.ps1
   ```
3. Upload the new `store\HardwareInfo_Store_<version>_x64.msix` in a new Partner Center submission and update **What's new in this version**.
