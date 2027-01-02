using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum ATPLCameraView
    {
        Cockpit,
        SideProfile,
        TopRadar,
        PlaneCam,
        Custom,
        Intro
    }

    public enum PilotRank
    {
        CadetFO,
        SeniorFO,
        LineCaptain,
        TRECheckAirman
    }

    [Serializable]
    public class ATPLQuizData
    {
        [TextArea(2, 4)] public string question;
        public string[] options;
        public int correctIndex;
        [TextArea(2, 4)] public string explanation;
    }

    [Serializable]
    public class ATPLCrewRoles
    {
        public string pilotFlying;
        public string pilotMonitoring;
        public string atcRole;
    }

    [Serializable]
    public class ATPLSceneData
    {
        public int id;
        public string title;
        public string subtitle;
        public string figRef;
        public string navMode;
        public ATPLCameraView defaultCam;
        [TextArea(3, 6)] public string theory;
        [TextArea(3, 6)] public string voScript;
        public ATPLCrewRoles crewRoles;
        public ATPLQuizData quiz;

        // Interactive Lab Controls configuration
        public string labControlLabel1;
        public float labMin1 = 0f;
        public float labMax1 = 100f;
        public float labDefault1 = 50f;
        public string labUnit1 = "";

        public string labControlLabel2;
        public float labMin2 = 0f;
        public float labMax2 = 100f;
        public float labDefault2 = 50f;
        public string labUnit2 = "";

        public string formulaTemplate;
    }

    public static class ATPL_CurriculumDatabase
    {
        public static List<ATPLSceneData> GetScenes()
        {
            return new List<ATPLSceneData>
            {
                // SCENE 1
                new ATPLSceneData
                {
                    id = 1,
                    title = "Introduction & Problem Framing",
                    subtitle = "Cockpit POV & Visibility Degradation",
                    figRef = "Scene 1 • ICAO Doc 8168 PANS-OPS Visual vs IMC",
                    navMode = "VISUAL / IMC",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "Welcome to the flight deck. In clear VMC on a single runway, holding the centerline on a 3\u00B0 sight picture is intuitive. Now add parallel runways, an unfamiliar international hub at dusk, and finally fog dropping visibility below 200 m. Your visual cues vanish, yet you must still guide the aircraft safely. That is why Instrument Approach Procedures exist: strict lateral and vertical guidance prevents terrain or runway confusion.",
                    voScript = "Welcome to the flight deck. In clear VMC on a single runway, holding the centerline on a 3\u00B0 sight picture is intuitive. Now add parallel runways, an unfamiliar international hub at dusk, and finally fog dropping visibility below 200 m. Your visual cues vanish, yet you must still guide the aircraft safely. That is why Instrument Approach Procedures exist: strict lateral and vertical guidance prevents terrain or runway confusion.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Hand-flies or monitors autopilot tracking localizer and glideslope. Eyes scanning flight instruments.",
                        pilotMonitoring = "Calls 1,000 ft, 500 ft, 100 ft above minima, and verifies approach lighting visual acquisition.",
                        atcRole = "Issues approach clearance, runway assignment (09L), and reports current RVR (Runway Visual Range)."
                    },
                    labControlLabel1 = "RVR Fog Visibility (Meters)",
                    labMin1 = 75f,
                    labMax1 = 5000f,
                    labDefault1 = 200f,
                    labUnit1 = " m",
                    labControlLabel2 = "Approach Lighting Intensity",
                    labMin2 = 0f,
                    labMax2 = 100f,
                    labDefault2 = 80f,
                    labUnit2 = " %",
                    formulaTemplate = "RVR = {val1}m | Lighting = {val2}% | Status: CAT IIIB Autoland",
                    quiz = new ATPLQuizData
                    {
                        question = "What is the primary consideration dictating the design of all instrument approach and departure procedures in IMC?",
                        options = new string[]
                        {
                            "Obstacle clearance and safe terrain separation along a defined track and descent profile",
                            "Minimizing fuel burn during high-speed descents below 10,000 ft",
                            "Allowing pilots to fly visually without cockpit instruments in fog"
                        },
                        correctIndex = 0,
                        explanation = "Per ICAO Doc 8168 (PANS-OPS), because visual reference in IMC may be minimal or non-existent, obstacle clearance is the primary safety consideration."
                    }
                },

                // SCENE 2
                new ATPLSceneData
                {
                    id = 2,
                    title = "Straight-In Approach",
                    subtitle = "Straight-In (<=30°) vs Circling & DA/MDA",
                    figRef = "Scene 2 • ICAO Straight-In Criteria & Minima Gates",
                    navMode = "PA vs NPA",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "A Straight-In Approach aligns the final approach track with the extended runway centerline whenever feasible. For a Non-Precision Approach (NPA), the track must be within 30\u00B0 of centerline; beyond that, fly a Circling Approach or accept ATC radar vectors. Note the two altitude gates: Precision approaches end at Decision Altitude (DA/DH), where a go-around may briefly dip below the line. Non-Precision approaches use Minimum Descent Altitude (MDA/MDH)",
                    voScript = "A Straight-In Approach aligns the final approach track with the extended runway centerline whenever feasible. For a Non-Precision Approach (NPA), the track must be within 30\u00B0 of centerline; beyond that, fly a Circling Approach or accept ATC radar vectors. Note the two altitude gates: Precision approaches end at Decision Altitude (DA/DH), where a go-around may briefly dip below the line. Non-Precision approaches use Minimum Descent Altitude (MDA/MDH)",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Maintains descent path; initiates go-around immediately if visual references are not established at DA/MDA.",
                        pilotMonitoring = "Verifies altitude vs distance checks every 1 NM, calls 'DECIDE' at DA/DH or 'MINIMUMS' at MDA/MDH.",
                        atcRole = "Monitors final approach separation and issues missed approach instructions if separation is compromised."
                    },
                    labControlLabel1 = "Track Offset Angle",
                    labMin1 = 0f,
                    labMax1 = 45f,
                    labDefault1 = 15f,
                    labUnit1 = " deg",
                    labControlLabel2 = "Descent Path Angle",
                    labMin2 = 2.5f,
                    labMax2 = 4.0f,
                    labDefault2 = 3.0f,
                    labUnit2 = " deg",
                    formulaTemplate = "Angle: {val1}° | Classification: {val1 <= 30 ? 'STRAIGHT-IN' : 'CIRCLING REQUIRED'} | Path: {val2}°",
                    quiz = new ATPLQuizData
                    {
                        question = "What is the maximum angle between the final approach track and the extended runway centerline for a Non-Precision Approach to still be classified as 'Straight-In'?",
                        options = new string[] { "15 degrees", "30 degrees", "45 degrees" },
                        correctIndex = 1,
                        explanation = "ICAO Doc 8168 Vol I states that for a non-precision approach to be regarded as straight-in, the angle between the final approach track and runway centerline must not exceed 30°."
                    }
                },

                // SCENE 3
                new ATPLSceneData
                {
                    id = 3,
                    title = "Aircraft Speed Limits & Vat",
                    subtitle = "ICAO Approach Categories A through E (Figure 8.1)",
                    figRef = "Oxford ATPL Figure 8.1 • Aircraft Categories & Vat",
                    navMode = "SPEED CAT A-E",
                    defaultCam = ATPLCameraView.TopRadar,
                    theory = "All types of Aircrafts fly the same chart, yet turn radius varies with TAS\u00B2, so ICAO groups aircraft into Categories A to E by Indicated Airspeed at the threshold (Vat): Vat = 1.3 \u00D7 VS0 (or 1.23 \u00D7 VSR0) at maximum certificated landing mass. Higher categories need wider obstacle protection areas in initial, final, circling and missed approach turns.",
                    voScript = "All types of Aircrafts fly the same chart, yet turn radius varies with TAS\u00B2, so ICAO groups aircraft into Categories A to E by Indicated Airspeed at the threshold (Vat): Vat = 1.3 \u00D7 VS0 (or 1.23 \u00D7 VSR0) at maximum certificated landing mass. Higher categories need wider obstacle protection areas in initial, final, circling and missed approach turns.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Maintains Vat + wind additive (Vapp = Vat + 1/3 headwind component, min +5 kt).",
                        pilotMonitoring = "Confirms landing weight, calculates Vref/Vat from FMS, cross-checks speed tape bug.",
                        atcRole = "Spaces aircraft on final approach based on speed category and wake turbulence categories."
                    },
                    labControlLabel1 = "Vat Speed (Knots)",
                    labMin1 = 80f,
                    labMax1 = 180f,
                    labDefault1 = 135f,
                    labUnit1 = " kt",
                    labControlLabel2 = "Bank Angle (Degrees)",
                    labMin2 = 15f,
                    labMax2 = 30f,
                    labDefault2 = 25f,
                    labUnit2 = " deg",
                    formulaTemplate = "Vat = {val1} kt -> Category: {val1 < 91 ? 'CAT A' : val1 < 121 ? 'CAT B' : val1 < 141 ? 'CAT C' : val1 < 166 ? 'CAT D' : 'CAT E'} | Turn Radius: {R = (val1*0.5144)*(val1*0.5144)/(9.81*tan(val2))} m",
                    quiz = new ATPLQuizData
                    {
                        question = "An aircraft has a reference stall speed in landing configuration (VSR0) of 108 kt at max landing mass. Using Vat = 1.23 * VSR0 (133 kt), which ICAO Approach Category does it belong to?",
                        options = new string[] { "Category B (91-120 kt)", "Category C (121-140 kt)", "Category D (141-165 kt)" },
                        correctIndex = 1,
                        explanation = "Category C covers threshold speeds (Vat) from 121 kt to 140 kt. 133 kt falls squarely within Category C."
                    }
                },

                // SCENE 4
                new ATPLSceneData
                {
                    id = 4,
                    title = "Sector Altitudes",
                    subtitle = "Minimum Sector Altitudes & Terminal Arrival Altitudes",
                    figRef = "Oxford ATPL Figure 8.3 & 8.4 • MSA 25 NM Sectors",
                    navMode = "CRT RADAR MSA",
                    defaultCam = ATPLCameraView.TopRadar,
                    theory = "Before joining the approach, how low can you descend? Minimum Sector Altitude (MSA) covers a 25 NM radius around a navaid or aerodrome reference point, plus a 5 NM buffer, divided into quadrants/sectors. Each quadrant shows its highest peak; at or above MSA you get at least 1,000 ft (300 m) Minimum Obstacle Clearance (MOC) over every obstacle, or 2,000 ft (600 m) in mountainous terrain. On RNAV approaches, Terminal Arrival Altitudes (TAA) replace MSA around the Basic-T IAF/IF waypoints.",
                    voScript = "Before joining the approach, how low can you descend? Minimum Sector Altitude (MSA) covers a 25 NM radius around a navaid or aerodrome reference point, plus a 5 NM buffer, divided into quadrants/sectors. Each quadrant shows its highest peak; at or above MSA you get at least 1,000 ft (300 m) Minimum Obstacle Clearance (MOC) over every obstacle, or 2,000 ft (600 m) in mountainous terrain. On RNAV approaches, Terminal Arrival Altitudes (TAA) replace MSA around the Basic-T IAF/IF waypoints.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Never descends below published sector MSA until established on an authorized arrival or approach segment.",
                        pilotMonitoring = "Verifies radar altimeter, checks sector boundaries when turning across quadrants, calls MSA cross-checks.",
                        atcRole = "Provides minimum radar vectoring altitudes (MRVA), which may be lower than MSA due to radar terrain surveillance."
                    },
                    labControlLabel1 = "Peak Mountain Height (FT)",
                    labMin1 = 1000f,
                    labMax1 = 8000f,
                    labDefault1 = 3450f,
                    labUnit1 = " ft",
                    labControlLabel2 = "Terrain Buffer (MOC)",
                    labMin2 = 1000f,
                    labMax2 = 2000f,
                    labDefault2 = 1000f,
                    labUnit2 = " ft",
                    formulaTemplate = "Highest Peak: {val1} ft + MOC {val2} ft -> Rounded MSA = {ceil((val1+val2)/100)*100} ft MSL",
                    quiz = new ATPLQuizData
                    {
                        question = "What Minimum Obstacle Clearance (MOC) and radius does a standard Minimum Sector Altitude (MSA) provide over non-mountainous terrain?",
                        options = new string[] { "500 ft within 15 NM", "1,000 ft within 25 NM", "1,500 ft within 50 NM" },
                        correctIndex = 1,
                        explanation = "Per ICAO Doc 8168, a standard MSA provides at least 1,000 ft (300 m) of obstacle clearance within a 25 NM radius of the navigation facility."
                    }
                },

                // SCENE 5
                new ATPLSceneData
                {
                    id = 5,
                    title = "ILS & Precision vs Non-Precision Rules",
                    subtitle = "Instrument Landing System, Localizer & Glideslope",
                    figRef = "Scene 5 • Localizer, Glideslope & GS-Out Failure Downgrade",
                    navMode = "ILS / LOC ONLY",
                    defaultCam = ATPLCameraView.Cockpit,
                    theory = "A Precision Approach gives both lateral and vertical guidance. The VHF Localizer guides laterally within \u00B12.5\u00B0 full-scale; the UHF Glideslope guides vertically on a 3\u00B0 nominal slope, \u00B10.7\u00B0 full-scale. \nthe red Glideslope flag drops and the approach immediately downgrades to a Non-Precision, Localizer-Only (2D) approach, flown to the higher published LOC-only MDA/H (system minimum \u2265 250 ft).",
                    voScript = "A Precision Approach gives both lateral and vertical guidance. The VHF Localizer guides laterally within \u00B12.5\u00B0 full-scale; the UHF Glideslope guides vertically on a 3\u00B0 nominal slope, \u00B10.7\u00B0 full-scale. \nthe red Glideslope flag drops and the approach immediately downgrades to a Non-Precision, Localizer-Only (2D) approach, flown to the higher published LOC-only MDA/H (system minimum \u2265 250 ft).",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Tracks raw data LOC and GS needles, follows flight director bars.",
                        pilotMonitoring = "Monitors flags on PFD/ND, calls 'GLIDESLOPE' if deflection exceeds 1 dot, calls 'LOCALIZER' if > 1 dot.",
                        atcRole = "Advises pilots immediately if glideslope radiates outside tolerances or switches to backup antenna."
                    },
                    labControlLabel1 = "LOC Deflection Dots",
                    labMin1 = -2.5f,
                    labMax1 = 2.5f,
                    labDefault1 = 0f,
                    labUnit1 = " dots",
                    labControlLabel2 = "GS Deflection Dots",
                    labMin2 = -2.0f,
                    labMax2 = 2.0f,
                    labDefault2 = 0f,
                    labUnit2 = " dots",
                    formulaTemplate = "LOC: {val1} dots | GS: {val2} dots | Mode: FULL ILS CAT I",
                    quiz = new ATPLQuizData
                    {
                        question = "What happens if the ILS Glide Path (Glideslope) becomes inoperative during an ILS approach?",
                        options = new string[]
                        {
                            "The approach immediately downgrades to a Non-Precision Localizer-only (LOC) approach with a higher MDA",
                            "The flight can continue to the original CAT I Decision Altitude using barometric altimeter alone",
                            "The approach classification changes automatically to an RNAV RNP approach"
                        },
                        correctIndex = 0,
                        explanation = "Without vertical ILS guidance, the approach ceases to be a precision approach and becomes a non-precision LOC-only approach with higher minima (MDA/MDH)."
                    }
                },

                // SCENE 6
                new ATPLSceneData
                {
                    id = 6,
                    title = "Precision Approach Categories",
                    subtitle = "Minima, Approach Lights & Decision Heights",
                    figRef = "Oxford ATPL Figure 8.5 • CAT I, CAT II, CAT IIIA/B/C",
                    navMode = "CAT I - IIIC",
                    defaultCam = ATPLCameraView.Cockpit,
                    theory = "Precision approaches are categorized by Decision Height (DH) and Runway Visual Range (RVR).\n\u2022 CAT I: DH \u2265 200 ft (60 m), RVR \u2265 550 m (or visibility \u2265 800 m). Approach lights and threshold are clearly visible.\n\u2022 CAT II: 100 ft \u2264 DH < 200 ft, RVR \u2265 300 m. You see only a short segment of \u22653 consecutive lights plus a lateral crossbar.\n\u2022 CAT IIIA: DH < 100 ft, RVR \u2265 200 m.\n\u2022 CAT IIIB: DH < 50 ft (or no DH), 75 m \u2264 RVR < 200 m.\n\u2022 CAT IIIC: no DH (0 ft), no RVR limit (0 m).\n\"By CAT IIIB and IIIC, you rely on fail-operational autoland right onto the Runway.",
                    voScript = "Precision approaches are categorized by Decision Height (DH) and Runway Visual Range (RVR).\n\u2022 CAT I: DH \u2265 200 ft (60 m), RVR \u2265 550 m (or visibility \u2265 800 m). Approach lights and threshold are clearly visible.\n\u2022 CAT II: 100 ft \u2264 DH < 200 ft, RVR \u2265 300 m. You see only a short segment of \u22653 consecutive lights plus a lateral crossbar.\n\u2022 CAT IIIA: DH < 100 ft, RVR \u2265 200 m.\n\u2022 CAT IIIB: DH < 50 ft (or no DH), 75 m \u2264 RVR < 200 m.\n\u2022 CAT IIIC: no DH (0 ft), no RVR limit (0 m).\n\"By CAT IIIB and IIIC, you rely on fail-operational autoland right onto the Runway.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Monitors autoland roll-out guidance and thrust levers; hands on throttles ready for immediate go-around.",
                        pilotMonitoring = "Eyes looking outside below 200 ft to call 'CONTACT' on approach lights or runway threshold.",
                        atcRole = "Enforces Low Visibility Procedures (LVP), protecting ILS sensitive and critical areas on taxiways."
                    },
                    labControlLabel1 = "Decision Height (DH)",
                    labMin1 = 0f,
                    labMax1 = 200f,
                    labDefault1 = 100f,
                    labUnit1 = " ft",
                    labControlLabel2 = "Runway Visual Range (RVR)",
                    labMin2 = 75f,
                    labMax2 = 1000f,
                    labDefault2 = 350f,
                    labUnit2 = " m",
                    formulaTemplate = "DH: {val1} ft | RVR: {val2} m -> Category: {val1 >= 200 ? 'CAT I' : val1 >= 100 ? 'CAT II' : val2 >= 175 ? 'CAT IIIA' : 'CAT IIIB'}",
                    quiz = new ATPLQuizData
                    {
                        question = "Which Precision Approach Category applies when Decision Height is lower than 50 ft (or No DH) and Runway Visual Range (RVR) is at least 75 m?",
                        options = new string[] { "Category II", "Category IIIA", "Category IIIB" },
                        correctIndex = 2,
                        explanation = "Per ICAO Annex 6 and Doc 8168, Category IIIB operations feature a DH below 50 ft (or no DH) and an RVR down to 75 m."
                    }
                },

                // SCENE 7
                new ATPLSceneData
                {
                    id = 7,
                    title = "VOR & Circling Approaches",
                    subtitle = "Visual Manoeuvring & Protected Circling Airspace",
                    figRef = "Oxford ATPL Figure 8.21 • Circling Approach VM(C) Geometry",
                    navMode = "VOR / VM(C)",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "Surface wind is 070 at 22 knots: a hefty tailwind on Runway 25R.\n \nThe pilot flies  the VOR down to Circling MDA/H in VMC . Once visual, maneuver within the Circling Protection Area, holding MDA/H and keeping the threshold in sight until aligned for final on Runway 07L.",
                    voScript = "Surface wind is 070 at 22 knots: a hefty tailwind on Runway 25R.\n \nThe pilot flies  the VOR down to Circling MDA/H in VMC . Once visual, maneuver within the Circling Protection Area, holding MDA/H and keeping the threshold in sight until aligned for final on Runway 07L.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Manoeuvres visually within protected boundary; maintains MDA until aligned with landing runway.",
                        pilotMonitoring = "Continuously cross-checks altitude and distance from thresholds; calls immediate go-around if runway contact is lost.",
                        atcRole = "Issues circling clearance ('Cleared VOR Runway 25R, Circle to Runway 07L')."
                    },
                    labControlLabel1 = "Circling Radius (Cat C)",
                    labMin1 = 2.0f,
                    labMax1 = 6.0f,
                    labDefault1 = 4.2f,
                    labUnit1 = " NM",
                    labControlLabel2 = "Circling MDA Floor",
                    labMin2 = 400f,
                    labMax2 = 1200f,
                    labDefault2 = 680f,
                    labUnit2 = " ft",
                    formulaTemplate = "Category C Circling: Protected Radius = {val1} NM | MDA = {val2} ft AGL",
                    quiz = new ATPLQuizData
                    {
                        question = "If visual reference is lost while executing a circling approach to land, what initial action must the pilot take?",
                        options = new string[]
                        {
                            "Descend immediately to establish ground contact below cloud base",
                            "Initiate an immediate climbing turn toward the landing runway and join the published missed approach",
                            "Turn immediately 90 degrees away from the airport toward open water"
                        },
                        correctIndex = 1,
                        explanation = "ICAO Doc 8168 states that if visual reference is lost during circling, the pilot must make an initial climbing turn toward the landing runway to remain within protected airspace before tracking the published missed approach."
                    }
                },

                // SCENE 8
                new ATPLSceneData
                {
                    id = 8,
                    title = "Procedural Rules & Limitations",
                    subtitle = "Descent Gradients & The 1,000 ft Approach Ban",
                    figRef = "Oxford ATPL 8.11 & 8.12 • Approach Ban & Descent Limits",
                    navMode = "1000 FT BAN",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "An IFR flight must complete the full published approach unless ATC clears a Visual Approach (RVR \u2265 800 m) or provides radar vectors. Look at the 1,000 feet Approach Ban Gate on glidepath. If reported RVR-visibility is below minima while you are still above 1,000 feet AGL, you may not pass the gate. If you have already passed below 1,000 feet AGL when the weather drops, you may continue to DA/H or MDA/H to check for visual reference",
                    voScript = "An IFR flight must complete the full published approach unless ATC clears a Visual Approach (RVR \u2265 800 m) or provides radar vectors. Look at the 1,000 feet Approach Ban Gate on glidepath. If reported RVR-visibility is below minima while you are still above 1,000 feet AGL, you may not pass the gate. If you have already passed below 1,000 feet AGL when the weather drops, you may continue to DA/H or MDA/H to check for visual reference",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Monitors 1,000 ft gate; executes missed approach if ban criteria are triggered.",
                        pilotMonitoring = "Calculates requirement vs reported RVR; calls 'APPROACH BAN - GO AROUND' or 'CONTINUE'.",
                        atcRole = "Transmits rapid RVR changes at touchdown, midpoint, and stop end sensors."
                    },
                    labControlLabel1 = "Aircraft Altitude (AAL)",
                    labMin1 = 200f,
                    labMax1 = 2500f,
                    labDefault1 = 1200f,
                    labUnit1 = " ft",
                    labControlLabel2 = "Reported RVR",
                    labMin2 = 200f,
                    labMax2 = 1200f,
                    labDefault2 = 450f,
                    labUnit2 = " m",
                    formulaTemplate = "Alt: {val1} ft | RVR: {val2} m (Min: 550m) -> Status: {val1 > 1000 && val2 < 550 ? 'APPROACH BAN AT 1000 FT' : 'LEGAL TO PROCEED'}",
                    quiz = new ATPLQuizData
                    {
                        question = "Under standard Approach Ban regulations, if reported RVR is below published minima, where is the legal cut-off point beyond which the approach cannot be continued?",
                        options = new string[]
                        {
                            "1,000 ft above aerodrome level (or final approach fix)",
                            "At the runway threshold",
                            "At 10,000 ft MSL during transition"
                        },
                        correctIndex = 0,
                        explanation = "Per ICAO Doc 8168 and EASA rules, the approach ban takes effect at 1,000 ft AAL (or outer marker/FAF). If RVR is below minima at this point, you cannot continue."
                    }
                },

                // SCENE 9
                new ATPLSceneData
                {
                    id = 9,
                    title = "Procedure Design & Characteristics",
                    subtitle = "Primary vs Secondary Areas & Obstacle Clearance",
                    figRef = "Oxford ATPL Figure 8.9 • Primary & Secondary MOC Taper",
                    navMode = "MOC TAPER",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "Every approach segment forms a protective trough. The central Primary Area, 50% of total width, gives full 100% MOC across its width. The two outer Secondary Areas, 25% each side, taper MOC linearly from 100% at the primary boundary to zero at the outer edge.",
                    voScript = "Every approach segment forms a protective trough. The central Primary Area, 50% of total width, gives full 100% MOC across its width. The two outer Secondary Areas, 25% each side, taper MOC linearly from 100% at the primary boundary to zero at the outer edge.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Keeps navigation needles centered within primary area half-scale deflection.",
                        pilotMonitoring = "Monitors cross-track error (XTK) on FMS, alerting PF if cross-track exceeds 0.2 NM.",
                        atcRole = "Monitors radar flight path adherence and warns aircraft deviating toward secondary borders."
                    },
                    labControlLabel1 = "Cross-Track Offset",
                    labMin1 = 0f,
                    labMax1 = 4.0f,
                    labDefault1 = 1.2f,
                    labUnit1 = " NM",
                    labControlLabel2 = "Primary Area Half-Width",
                    labMin2 = 1.0f,
                    labMax2 = 3.0f,
                    labDefault2 = 1.5f,
                    labUnit2 = " NM",
                    formulaTemplate = "Offset: {val1} NM -> Zone: {val1 <= val2 ? 'PRIMARY (100% MOC)' : 'SECONDARY (MOC TAPERING)'}",
                    quiz = new ATPLQuizData
                    {
                        question = "What is the Minimum Obstacle Clearance (MOC) provided at the OUTER edge of the Secondary Area of an instrument approach segment?",
                        options = new string[] { "Full MOC (same as primary)", "Half (50%) of primary MOC", "Zero (0 ft)" },
                        correctIndex = 2,
                        explanation = "Per ICAO Doc 8168, MOC reduces linearly across the secondary area from full primary MOC at the inner boundary down to zero at the outer edge."
                    }
                },

                // SCENE 10 (STAR)
                new ATPLSceneData
                {
                    id = 10,
                    title = "Standard Terminal Arrival",
                    subtitle = "Routing from En-Route to Initial Approach Fix",
                    figRef = "Oxford ATPL Figure 8.7 • STAR Altitude & Speed Gates",
                    navMode = "STAR FIG 8.7",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "A STAR is a published IFR arrival route linking a significant point on an en-route ATS airway to the Initial Approach Fix (IAF). It streamlines traffic flow, reduces ATC radio congestion, and carries pre-published altitude and speed restrictions. Our holographic overlay runs from LOREL (FL180) through step-down speed and altitude gates to IAF DELTA (4,000 ft).",
                    voScript = "A STAR is a published IFR arrival route linking a significant point on an en-route ATS airway to the Initial Approach Fix (IAF). It streamlines traffic flow, reduces ATC radio congestion, and carries pre-published altitude and speed restrictions. Our holographic overlay runs from LOREL (FL180) through step-down speed and altitude gates to IAF DELTA (4,000 ft).",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Manages VNAV descent profile; uses speedbrakes if high on energy profile.",
                        pilotMonitoring = "Cross-checks altitude constraints on FMC LEGS page with published STAR chart.",
                        atcRole = "Issues STAR clearances ('Descend via the BEXIL 1A arrival, level at IAF at 4,000 ft')."
                    },
                    labControlLabel1 = "Descent Rate (FPM)",
                    labMin1 = 1000f,
                    labMax1 = 3000f,
                    labDefault1 = 1800f,
                    labUnit1 = " fpm",
                    labControlLabel2 = "Groundspeed (Knots)",
                    labMin2 = 180f,
                    labMax2 = 320f,
                    labDefault2 = 250f,
                    labUnit2 = " kt",
                    formulaTemplate = "GS: {val2} kt | ROD: {val1} fpm -> Descent Gradient = {(val1 / (val2 * 101.27)) * 100}%",
                    quiz = new ATPLQuizData
                    {
                        question = "Where does a Standard Terminal Arrival Route (STAR) normally terminate?",
                        options = new string[]
                        {
                            "At the Initial Approach Fix (IAF)",
                            "At the runway threshold",
                            "At the Final Approach Fix (FAF)"
                        },
                        correctIndex = 0,
                        explanation = "Per ICAO Doc 8168, a STAR terminates at the Initial Approach Fix (IAF) or Intermediate Fix (IF) where the approach procedure begins."
                    }
                },

                // SCENE 11
                new ATPLSceneData
                {
                    id = 11,
                    title = "The 5 Segments of an Instrument Approach",
                    subtitle = "Arrival, Initial, Intermediate, Final & Missed",
                    figRef = "Oxford ATPL Figure 8.8 • The 5 Approach Segments & CDFA",
                    navMode = "5 SEGMENTS",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "The 5 Segments of an Instrument Approach\nInitial Approach (IAF \u2192 IF): Leaves the en-route/arrival structure, aligns the aircraft toward the runway axis (via straight tracks, DME arcs, or procedure turns), and begins initial descent.\nIntermediate Approach (IF \u2192 FAF/FAP): Slows the aircraft, configures flaps and landing gear, and stabilizes on the final approach track before glidepath intercept.\nFinal Approach (FAF/FAP \u2192 MAPt/Runway): Executes a stabilized descent aligned with the runway down to the DA/DH (precision/APV) or MDA/MDH (non-precision) to transition visually for landing.\nMissed Approach (MAPt or DA/DH \u2192 Holding Fix): Initiates an immediate climb along a protected track away from obstacles if visual references are not acquired or a safe landing cannot be made.",
                    voScript = "The 5 Segments of an Instrument Approach\nInitial Approach (IAF \u2192 IF): Leaves the en-route/arrival structure, aligns the aircraft toward the runway axis (via straight tracks, DME arcs, or procedure turns), and begins initial descent.\nIntermediate Approach (IF \u2192 FAF/FAP): Slows the aircraft, configures flaps and landing gear, and stabilizes on the final approach track before glidepath intercept.\nFinal Approach (FAF/FAP \u2192 MAPt/Runway): Executes a stabilized descent aligned with the runway down to the DA/DH (precision/APV) or MDA/MDH (non-precision) to transition visually for landing.\nMissed Approach (MAPt or DA/DH \u2192 Holding Fix): Initiates an immediate climb along a protected track away from obstacles if visual references are not acquired or a safe landing cannot be made.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Calls for 'Flaps 1', 'Flaps 2', 'Gear Down', 'Flaps Full' during intermediate segment.",
                        pilotMonitoring = "Selects flaps, verifies gear three-green, completes landing checklist before FAF.",
                        atcRole = "Provides final landing clearance when preceding traffic clears runway."
                    },
                    labControlLabel1 = "Segment Selector",
                    labMin1 = 1f,
                    labMax1 = 5f,
                    labDefault1 = 4f,
                    labUnit1 = "",
                    labControlLabel2 = "Descent Profile Mode",
                    labMin2 = 0f,
                    labMax2 = 1f,
                    labDefault2 = 1f,
                    labUnit2 = "",
                    formulaTemplate = "Segment: {val1 == 1 ? 'ARRIVAL' : val1 == 2 ? 'INITIAL' : val1 == 3 ? 'INTERMEDIATE' : val1 == 4 ? 'FINAL (CDFA)' : 'MISSED APP'}",
                    quiz = new ATPLQuizData
                    {
                        question = "What is the Minimum Obstacle Clearance (MOC) provided in the Primary Area for the Initial and Intermediate segments respectively?",
                        options = new string[]
                        {
                            "Initial: 300 m (984 ft), Intermediate: 150 m (492 ft)",
                            "Initial: 1,000 ft, Intermediate: 1,000 ft",
                            "Initial: 150 m (492 ft), Intermediate: 75 m (246 ft)"
                        },
                        correctIndex = 0,
                        explanation = "ICAO Doc 8168 Vol I specifies that primary area MOC is 300 m (984 ft) in the initial segment and 150 m (492 ft) in the intermediate segment."
                    }
                },

                // SCENE 12
                new ATPLSceneData
                {
                    id = 12,
                    title = "System Minima & Minima Calculations",
                    subtitle = "OCA/H, System Minima & Rate of Descent",
                    figRef = "Oxford ATPL Figures 8.12 to 8.16 • System Minima & Datum Stacker",
                    navMode = "MINIMA LAB",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "\u2022 Precision DA/H: referenced to runway threshold elevation.\n\u2022 Non-precision MDH: max(OCH, system minimum). Referenced to aerodrome elevation, unless the threshold is more than 2 m (7 ft) below it.\n\u2022 Optimum descent gradient: 5.2% (3\u00B0 = 318 ft/NM). ROD (ft/min) \u2248 GS \u00D7 5.2.",
                    voScript = "\u2022 Precision DA/H: referenced to runway threshold elevation.\n\u2022 Non-precision MDH: max(OCH, system minimum). Referenced to aerodrome elevation, unless the threshold is more than 2 m (7 ft) below it.\n\u2022 Optimum descent gradient: 5.2% (3\u00B0 = 318 ft/NM). ROD (ft/min) \u2248 GS \u00D7 5.2.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Sets decision altitude / MDA bug on PFD and barometric altimeter.",
                        pilotMonitoring = "Independently checks chart minima box against aircraft category and available lighting.",
                        atcRole = "Broadcasts local QNH altimeter setting (crucial for correct true altitude)."
                    },
                    labControlLabel1 = "Calculated OCH (FT)",
                    labMin1 = 150f,
                    labMax1 = 500f,
                    labDefault1 = 210f,
                    labUnit1 = " ft",
                    labControlLabel2 = "Facility System Minimum",
                    labMin2 = 200f,
                    labMax2 = 400f,
                    labDefault2 = 300f,
                    labUnit2 = " ft",
                    formulaTemplate = "OCH: {val1} ft vs SysMin: {val2} ft -> Governed MDH = {max(val1, val2)} ft AGL",
                    quiz = new ATPLQuizData
                    {
                        question = "For a VOR/DME approach (System Minimum = 250 ft), if calculated OCH is 210 ft and Aerodrome Elevation is 400 ft (threshold at 398 ft), what are the minimum MDH and MDA?",
                        options = new string[]
                        {
                            "MDH 250 ft, MDA 650 ft",
                            "MDH 210 ft, MDA 610 ft",
                            "MDH 300 ft, MDA 700 ft"
                        },
                        correctIndex = 0,
                        explanation = "Because calculated OCH (210 ft) is lower than the System Minimum (250 ft), the higher system minimum governs: MDH = 250 ft. MDA = 400 ft + 250 ft = 650 ft MSL."
                    }
                },

                // SCENE 13
                new ATPLSceneData
                {
                    id = 13,
                    title = "Track Reversals & Procedure Turns",
                    subtitle = "45°/180°, 80°/260°, Base Turn & Racetracks",
                    figRef = "Oxford ATPL Figures 8.17 to 8.20 • Reversal Procedures",
                    navMode = "REVERSALS",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "Arriving over a single facility without an omnidirectional/DME arc IAF, you fly a Track Reversal at 25\u00B0 bank (Rate 1 = 3\u00B0/sec). \n\n\n1.  45\u00B0/180\u00B0 Procedure Turn: turn 45\u00B0 off the outbound track for 1 min or 1 min 15 sec then turn 180\u00B0 the opposite way to intercept inbound.\n2.  80\u00B0/260\u00B0 Procedure Turn: turn 80\u00B0 off outbound, after establishing the required heading then immediately reverse 260\u00B0 onto inbound\n3.  Base Turn / Teardrop: diverging outbound track, then turn inbound.\n4.  Racetrack: holding-shaped oval with a 1\u20133 min outbound leg.",
                    voScript = "Arriving over a single facility without an omnidirectional/DME arc IAF, you fly a Track Reversal at 25\u00B0 bank (Rate 1 = 3\u00B0/sec). \n\n\n1.  45\u00B0/180\u00B0 Procedure Turn: turn 45\u00B0 off the outbound track for 1 min or 1 min 15 sec then turn 180\u00B0 the opposite way to intercept inbound.\n2.  80\u00B0/260\u00B0 Procedure Turn: turn 80\u00B0 off outbound, after establishing the required heading then immediately reverse 260\u00B0 onto inbound\n3.  Base Turn / Teardrop: diverging outbound track, then turn inbound.\n4.  Racetrack: holding-shaped oval with a 1\u20133 min outbound leg.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Starts stopwatch when rolling wings-level on the 45° leg; flies 25° bank turn smoothly.",
                        pilotMonitoring = "Calls 'TIME - 1 MINUTE 15 SECONDS', monitors inbound localizer/radial needle alive.",
                        atcRole = "Approves reversal procedure turn; advises of any conflicting departing traffic."
                    },
                    labControlLabel1 = "Reversal Type",
                    labMin1 = 1f,
                    labMax1 = 4f,
                    labDefault1 = 1f,
                    labUnit1 = "",
                    labControlLabel2 = "Aircraft Category",
                    labMin2 = 1f,
                    labMax2 = 3f,
                    labDefault2 = 2f,
                    labUnit2 = "",
                    formulaTemplate = "Type: {val1 == 1 ? '45°/180°' : val1 == 2 ? '80°/260°' : val1 == 3 ? 'BASE TURN' : 'RACETRACK'} | Cat: {val2 == 1 ? 'A/B (60s)' : 'C/D/E (75s)'}",
                    quiz = new ATPLQuizData
                    {
                        question = "During a standard 45°/180° Procedure Turn (Figure 8.18), how long is the 45° offset leg timed from the start of the turn for Category C, D, and E aeroplanes?",
                        options = new string[] { "1 minute (60 seconds)", "1 minute 15 seconds (75 seconds)", "2 minutes (120 seconds)" },
                        correctIndex = 1,
                        explanation = "Per ICAO Doc 8168 Vol I and Oxford Figure 8.18, the outbound 45° leg is timed for 1 min (60 s) for Cat A and B, and 1 min 15 s (75 s) for Cat C, D, and E."
                    }
                },

                // SCENE 14
                new ATPLSceneData
                {
                    id = 14,
                    title = "The 3 Segments of a Missed Approach",
                    subtitle = "Initial, Intermediate & Final Climb",
                    figRef = "Oxford ATPL Figure 8.25 • 3-Phase Missed Approach & Early Turn Rule",
                    navMode = "MISSED APP",
                    defaultCam = ATPLCameraView.SideProfile,
                    theory = "The Missed Approach unfold in across three phases:\n1.  Initial : MAPt to Start of Climb . Arrest descent and establish climb. No turns > 15\u00B0.\n2.  Intermediate: Start of climb to the first point with 50 m (164 ft) MOC. Nominal 2.5% climb gradient. MOC 30 m (98 ft) in primary area. Max 15\u00B0 track change.\n3.  Final : from the 50 m MOC point to holding/en-route. MOC 50 m (164 ft). Turns > 15\u00B0 finally permitted.",
                    voScript = "The Missed Approach unfold in across three phases:\n1.  Initial : MAPt to Start of Climb . Arrest descent and establish climb. No turns > 15\u00B0.\n2.  Intermediate: Start of climb to the first point with 50 m (164 ft) MOC. Nominal 2.5% climb gradient. MOC 30 m (98 ft) in primary area. Max 15\u00B0 track change.\n3.  Final : from the 50 m MOC point to holding/en-route. MOC 50 m (164 ft). Turns > 15\u00B0 finally permitted.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Presses TOGA switches, calls 'GO AROUND, FLAPS 15', pitches up to go-around attitude.",
                        pilotMonitoring = "Selects flaps, verifies positive climb, calls 'POSITIVE CLIMB', selects gear up, calls ATC.",
                        atcRole = "Acknowledges missed approach call ('Speedbird 244 Go Around acknowledged, fly published missed approach 4,000 ft')."
                    },
                    labControlLabel1 = "Go-Around Distance to MAPt",
                    labMin1 = 0f,
                    labMax1 = 5f,
                    labDefault1 = 2.5f,
                    labUnit1 = " NM",
                    labControlLabel2 = "Climb Gradient (%)",
                    labMin2 = 2.5f,
                    labMax2 = 7.0f,
                    labDefault2 = 3.5f,
                    labUnit2 = " %",
                    formulaTemplate = "Initiation: {val1} NM early | Climb: {val2}% -> Mandate: MUST FLY OVER MAPt BEFORE TURNING",
                    quiz = new ATPLQuizData
                    {
                        question = "If a pilot initiates a missed approach EARLY (well before reaching the published MAPt), what procedure must be followed regarding turns?",
                        options = new string[]
                        {
                            "The pilot must fly track guidance to the MAPt before commencing any published turn",
                            "The pilot can execute the published turn immediately to save fuel",
                            "The pilot must turn 180 degrees immediately and return to cruise altitude"
                        },
                        correctIndex = 0,
                        explanation = "Per ICAO Doc 8168 Vol I, if a missed approach is initiated prior to the MAPt, the pilot shall proceed to the MAPt along the specified approach track before turning, to ensure obstacle clearance."
                    }
                },

                // SCENE 15
                new ATPLSceneData
                {
                    id = 15,
                    title = "Published Information & RNAV / PBN",
                    subtitle = "Basic-T RNAV Layout & LPV Guidance",
                    figRef = "Oxford ATPL Figure 8.29 • Basic-T RNAV/GNSS & LPV Minima",
                    navMode = "RNAV PBN",
                    defaultCam = ATPLCameraView.TopRadar,
                    theory = "A published chart presents communication frequencies, MSA, plan and profile views with the FAF Maltese cross, descent tables, and minima. In Performance-Based Navigation, the RNAV Basic-T layout uses three Initial Approach Fixes—Left, Center, and Right—spaced 90 degrees apart, feeding the IF, FAF, and Runway 25R without procedure turns. Three minima lines are published: LNAV to an MDA, LNAV/VNAV to a DA, and LPV using SBAS angular guidance down to a 200-foot Decision Height. Select different entry sectors and minima lines to experience modern PBN arrival efficiency.",
                    voScript = "A published chart presents communication frequencies, MSA, plan and profile views with the FAF Maltese cross, descent tables, and minima. In Performance-Based Navigation, the RNAV Basic-T layout uses three Initial Approach Fixes—Left, Center, and Right—spaced 90 degrees apart, feeding the IF, FAF, and Runway 25R without procedure turns. Three minima lines are published: LNAV to an MDA, LNAV/VNAV to a DA, and LPV using SBAS angular guidance down to a 200-foot Decision Height. Select different entry sectors and minima lines to experience modern PBN arrival efficiency.",
                    crewRoles = new ATPLCrewRoles
                    {
                        pilotFlying = "Selects RNP approach from FMS database; verifies 'RNP 0.3' active and green GPS integrity light.",
                        pilotMonitoring = "Verifies waypoint sequence in NAV display; monitors RNP containment bar.",
                        atcRole = "Clears aircraft direct to IAF ('Cleared direct BEXIL, cleared RNP Runway 09 approach')."
                    },
                    labControlLabel1 = "IAF Entry Sector",
                    labMin1 = 1f,
                    labMax1 = 3f,
                    labDefault1 = 2f,
                    labUnit1 = "",
                    labControlLabel2 = "Approach Minima Line",
                    labMin2 = 1f,
                    labMax2 = 3f,
                    labDefault2 = 1f,
                    labUnit2 = "",
                    formulaTemplate = "Entry: {val1 == 1 ? 'LEFT IAF' : val1 == 2 ? 'CENTER IAF' : 'RIGHT IAF'} | Minima: {val2 == 1 ? 'LPV (200 ft DA)' : val2 == 2 ? 'LNAV/VNAV' : 'LNAV (MDA)'}",
                    quiz = new ATPLQuizData
                    {
                        question = "On an RNAV (GNSS) RNP Approach chart (Figure 8.29), which minima line uses SBAS (WAAS/EGNOS) angular vertical guidance comparable to an ILS Category I Decision Height (down to 200 ft)?",
                        options = new string[] { "LPV (Localizer Performance with Vertical Guidance)", "LNAV (Lateral Navigation alone)", "Circling Minima" },
                        correctIndex = 0,
                        explanation = "LPV minima utilize SBAS satellite augmentation to generate high-precision lateral and vertical angular guidance down to a standard 200 ft Cat I Decision Altitude."
                    }
                }
            };
        }
    }
}

