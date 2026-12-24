# Aaranya Advanced Research Systems — Campus & Underground B1 Layout

- **Scene:** `Assets/Scenes/Blockout_ResearchCampus.unity`
- **Location:** Anamalai Hills, near Valparai, Coimbatore district, Tamil Nadu
- **Campus Boundary:** `180 m × 150 m` (`X: -90..+90`, `Z: -75..+75`)
- **Scale:** `1 Unity unit = 1 metre`

## Top-Down Master Plan
```
                        [ NORTH — AGRICULTURAL TRIALS & UTILITIES ]
        ┌────────────────────────────────────────────────────────────────────┐
        │  MaintenanceUtilityBlock (18×12m)    TrialPlots (4 × 9×12m)  Pond  │
        │  (Access B -> B1 Service Stair)                                    │
        │                                                                    │
        │  ┌──────────────────────────┐  ┌─────────────────────────────┐     │
        │  │  AdministrationBuilding  │  │  ResearchBlock_B (18×32m)   │     │
        │  │  (42×24m, 4 floors)      │  │  (2 floors, Eastern Wing)   │     │
        │  └──────────────────────────┘  └─────────────────────────────┘     │
        │     │                    │                                         │
        │  ┌──┴────────────────┐   │     ┌─────────────────────────────┐     │
        │  │ ResearchBlock_A   │   │     │  Greenhouse Complex (×3)    │     │
        │  │ (24×40m, 3 floors)│   │     │  (16×8m glass bays)         │     │
        │  │ (Access A -> B1)  │   │     └─────────────────────────────┘     │
        │  └───────────────────┘   │                                         │
        │                    [ Central Courtyard + Water Feature ]           │
        │                                                                    │
        │  [ Visitor Parking ]     [ Main Spine Road ]     [ Staff Parking ] │
        │                  [ SecurityBuilding (7×5m) ]                       │
        └──────────────────────[ SOUTH MAIN ENTRY (Z = -75) ]────────────────┘
```

## Underground_Facility_B1 (`75 m × 55 m`, `Y = -5.5 m` to `-1.1 m`)
Toggle `ResearchCampus/Terrain/Basement_Inspection_Cover` (`EditorOnly`) inactive in Scene view to inspect B1 from above.

| # | Room Name | Approx. Dimensions | Notes |
| --- | --- | --- | --- |
| 01 | `Room_01_UndergroundAccessCorridor` | `68 m × 4.0 m` | Main E–W spine corridor |
| 02 | `Room_02_SecurityCheckpoint` | `12 m × 10 m` | Primary B1 entry screening |
| 03 | `Room_03_DecontaminationRoom` | `12 m × 10 m` | Airlock & decon shower bay |
| 04 | `Room_04_BiologicalSpecimenStorage` | `12 m × 10 m` | Cold storage & sample racks |
| 05 | `Room_05_ResearchLaboratory` | `16 m × 12 m` | Primary illegal bio-cyber lab |
| 06 | `Room_06_RestrictedExperimentalChamber` | `18 m × 16 m` | Houses 3 bio-containment tanks |
| 07 | `Room_07_ContainmentRoom` | `14 m × 14 m` | High-security isolation |
| 08 | `Room_08_UndergroundServerRoom` | `12 m × 12 m` | Air-gapped data/telemetry core |
| 09 | `Room_09_ElectricalGeneratorRoom` | `10 m × 10 m` | Backup power & switchgear |
| 10 | `Room_10_MedicalExaminationRoom` | `10 m × 10 m` | Subject exam bay |
| 11 | `Room_11_ObservationRoom` | `10 m × 6 m` | Glass-fronted overlook |
| 12 | `Room_12_EmergencyIsolationRoom` | `10 m × 10 m` | Quarantine chamber |
| 13 | `Room_13_RestrictedResearchArchive` | `10 m × 10 m` | Physical & cold-drive records |
| 14 | `Room_14_ServiceCorridor` | `3.6 m × 42 m` | N–S utility & Access B link |

## Fresh_State vs Damaged_State Mapping (Editor Note)
Toggle `ResearchCampus/Fresh_State` and `ResearchCampus/Damaged_State` in the Hierarchy:
- `DMG_MainGate_BrokenBarrier`, `DMG_MainGate_OvergrownVines` → `MainEntrance` / `SecurityBuilding`
- `DMG_AdminTower_RoofCollapse`, `DMG_AdminTower_DebrisPile` → `AdministrationBuilding`
- `DMG_ResearchA_WallBreach`, `DMG_ResearchA_Debris` → `ResearchBlock_A`
- `DMG_Courtyard_MonsoonPuddle`, `DMG_Courtyard_Overgrowth` → `Courtyard` / `Roads`
- `DMG_AbandonedCar_01` → `Parking/Visitor_Parking_Lot`

