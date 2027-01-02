const fs = require('fs');

const scenePath = 'Assets/Scenes/MainScene.unity';
let content = fs.readFileSync(scenePath, 'utf8');

// 1. Rename FInal_phase button to Final_phase
if (content.includes('m_Name: FInal_phase')) {
    content = content.replace('m_Name: FInal_phase', 'm_Name: Final_phase');
    console.log('Renamed FInal_phase -> Final_phase');
} else {
    console.log('FInal_phase already renamed or not found');
}

// 2. Locate MissedApproachFlightController &1841522684
const ctrlMarker = '&1841522684\nMonoBehaviour:';
const ctrlIdx = content.indexOf(ctrlMarker);
if (ctrlIdx === -1) {
    console.error('Could not find &1841522684 in scene!');
    process.exit(1);
}

const nextHeader = content.indexOf('\n--- !u!', ctrlIdx);
const ctrlBlock = content.substring(ctrlIdx, nextHeader);

// Replacement block for &1841522684
const newBlock = `&1841522684
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1841522683}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 8ccb7e50d1d43ac47b72c943aa136704, type: 3}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::MissedApproachFlightController
  aircraft: {fileID: 3270044545825218849}
  pathLineRenderer: {fileID: 603420262}
  pathWaypoints:
  - {fileID: 1928256865}
  - {fileID: 1621966412}
  - {fileID: 533397411}
  - {fileID: 1054833653}
  aircraftScale: 100
  enforceAircraftScale: 1
  lineMaterial: {fileID: 2100000, guid: 9fa58f7f549e31a46bfe19f63f51823c, type: 2}
  pathLineWidth: 0.35
  arrowLength: 1.5
  arrowWingWidth: 2
  segmentStyles:
  - segmentName: Initial Phase
    segmentColor: {r: 0.25, g: 0.85, b: 1, a: 1}
    showArrowAtEnd: 1
  - segmentName: Intermediate Phase
    segmentColor: {r: 1, g: 0.85, b: 0.25, a: 1}
    showArrowAtEnd: 1
  - segmentName: Final Phase
    segmentColor: {r: 0.3, g: 1, b: 0.5, a: 1}
    showArrowAtEnd: 1
  verticalLineMaterial: {fileID: 0}
  verticalLineWidth: 0.35
  verticalLineDrawDuration: 0.5
  dualArrowsOnVerticalLine: 1
  verticalLineTextureMode: 0
  snapToStartOnAwake: 1
  initialStartRotationEuler: {x: -106.15, y: 0, z: 0}
  flightSpeed: 40
  rotationSmoothSpeed: 6
  flightPhases:
  - phaseName: Initial Phase
    targetWaypointIndex: 1
    phaseRotationEuler: {x: -106.54, y: 0, z: 0}
    snapRotationOnPhaseStart: 0
    drawVerticalLineOnArrival: 1
    bottomGroundPoint: {fileID: 1089633269}
    startLineFromAircraft: 1
    verticalLineColor: {r: 0.4, g: 0.9, b: 1, a: 1}
    clearanceLabelObject: {fileID: 0}
    phaseButton: {fileID: 1119625457}
    dropdownPanel: {fileID: 0}
    contentText: {fileID: 0}
    typewriterText: "Initial Phase:\\nBegins at the Missed Approach Point (MAPt) and continues until climb is established.\\nNo turns are allowed during this phase."
    voiceOverClips: []
    originalButtonScale: {x: 0, y: 0, z: 0}
  - phaseName: Intermediate Phase
    targetWaypointIndex: 2
    phaseRotationEuler: {x: -102, y: 0, z: 0}
    snapRotationOnPhaseStart: 0
    drawVerticalLineOnArrival: 1
    bottomGroundPoint: {fileID: 801770059}
    startLineFromAircraft: 1
    verticalLineColor: {r: 1, g: 0.9, b: 0.4, a: 1}
    clearanceLabelObject: {fileID: 0}
    phaseButton: {fileID: 1714156055}
    dropdownPanel: {fileID: 0}
    contentText: {fileID: 0}
    typewriterText: "Intermediate Phase:\\nClimb continues straight ahead at a minimum 2.5% climb gradient.\\nProvides 30m obstacle clearance. Turns up to 15\\u00b0 are permitted."
    voiceOverClips: []
    originalButtonScale: {x: 0, y: 0, z: 0}
  - phaseName: Final Phase
    targetWaypointIndex: 3
    phaseRotationEuler: {x: -90, y: 0, z: 0}
    snapRotationOnPhaseStart: 0
    drawVerticalLineOnArrival: 0
    bottomGroundPoint: {fileID: 0}
    startLineFromAircraft: 1
    verticalLineColor: {r: 0.3, g: 1, b: 0.5, a: 1}
    clearanceLabelObject: {fileID: 0}
    phaseButton: {fileID: 1436031185}
    dropdownPanel: {fileID: 0}
    contentText: {fileID: 0}
    typewriterText: "Final Phase:\\nBegins once 50m obstacle clearance is reached and can be maintained.\\nAircraft may level off, proceed to a holding fix, or conduct a new approach. Full turns are allowed."
    voiceOverClips: []
    originalButtonScale: {x: 0, y: 0, z: 0}
  typewriterSpeed: 0.03
  uiAnimationSpeed: 0.4
  nextButton: {fileID: 0}
  voiceOverAudioSource: {fileID: 0}
  typingAudioSource: {fileID: 0}
  typingClickSFX: {fileID: 0}`;

content = content.substring(0, ctrlIdx) + newBlock + content.substring(nextHeader);
fs.writeFileSync(scenePath, content, 'utf8');
console.log('Successfully updated MainScene.unity for Slide 11');
