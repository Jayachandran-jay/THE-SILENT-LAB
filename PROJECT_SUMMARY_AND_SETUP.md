# THE SILENT LAB — Development & Environment Summary

- **Engine:** Unity 6.7 LTS (`6000.7.0f1`), Universal Render Pipeline (URP `17.7.0`)
- **Project Path:** `/home/jay/myfirstproject`
- **Target Hardware:** NVIDIA RTX 2050 (4 GB VRAM), 16 GB RAM, Kali Linux
---
## 1. AI Agent & Unity-MCP Setup (Local-First)
- **Plugin:** `com.ivanmurzak.unity.mcp` (`2.1.0`) via OpenUPM (`Assets/Packages/manifest.json`)
- **CLI:** `unity-mcp-cli` (`2.1.0`) installed at `~/.local/bin/unity-mcp-cli`
- **Local Server:** `gamedev-mcp-server` on `http://127.0.0.1:22681` (`streamableHttp`, token-authenticated, loopback-only)
- **Antigravity Config:** `~/.gemini/config/mcp_config.json` & `~/.gemini/antigravity/mcp_config.json`
- **OpenCode Config:** `/home/jay/myfirstproject/opencode.json`
- **Shared Workspace Rules:** `/home/jay/myfirstproject/AGENTS.md`
---
## 2. Implemented Scenes & Systems
### Milestone 1 & 2: Playable Security Control Room & Investigation System
- **Scene:** `Assets/Scenes/FirstSignal_SecurityRoom.unity`
- **Scripts:**
  - `Assets/Scripts/Player/FirstPersonController.cs` (Input System + CharacterController)
  - `Assets/Scripts/Environment/EmergencyLightPulse.cs`
  - `Assets/Scripts/Interaction/` (`IInteractable.cs`, `EvidenceData.cs`, `InvestigationJournal.cs`, `InteractableEvidence.cs`, `PlayerInteraction.cs`)
  - `Assets/Scripts/UI/InvestigationHUD.cs`
  - `Assets/Scripts/Editor/SecurityRoomBuilder.cs`, `InvestigationSetupBuilder.cs`
- **Evidence Assets:** `Assets/Story/EV_01_ShiftLog.asset` through `EV_05_AirlockStatus.asset`

### Milestone 3: Modular 3D Environment Blockouts
1. **Aaranya Advanced Research Systems (Anamalai Hills, TN):**
   - Scene: `Assets/Scenes/Blockout_ResearchCampus.unity` (`180 m × 150 m` campus, Western Ghats terrain, `Fresh_State` / `Damaged_State`, `Underground_Facility_B1` `75 m × 55 m` with 14 rooms).
   - Layout: `Layouts/ResearchCampus_Layout.md`
2. **Protagonist's Home (Coimbatore, TN):**
   - Scene: `Assets/Scenes/Blockout_HeroApartment.unity` (`18 m × 14 m` 4-floor apartment, `~80 m²` cutaway unit with Living Room, Bedroom, Cybersecurity Workstation, Kitchen, Bathroom, Balcony).
   - Layout: `Layouts/HeroApartment_Layout.md`
3. **Chief Minister Vijay's Office (Chennai, TN):**
   - Scene: `Assets/Scenes/Blockout_CMOffice.unity` (`130 m × 100 m` government complex, 3-floor Secretariat building, `12 m × 9 m` private office with cinematography cameras).
   - Layout: `Layouts/CMOffice_Layout.md`

- **Blockout Builders:** `Assets/Scripts/Editor/Blockout/` (`BlockoutCommon.cs`, `BlockoutResearchCampusBuilder.cs`, `BlockoutHeroApartmentBuilder.cs`, `BlockoutCMOfficeBuilder.cs`)

