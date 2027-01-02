const fs = require("fs");

const scenePath = "Assets/Scenes/MainScene.unity";
let content = fs.readFileSync(scenePath, "utf8");

// 1. Add racetrackIntroClip right after introVoiceOverClip if not present
const introTarget = "  introVoiceOverClip: {fileID: 8300000, guid: 7add066a3fde3c043856ad7930d7d462, type: 3}\r\n";
const introReplacement = "  introVoiceOverClip: {fileID: 8300000, guid: 7add066a3fde3c043856ad7930d7d462, type: 3}\r\n  racetrackIntroClip: {fileID: 8300000, guid: 66fc6241de71600468d307d993cac041, type: 3}\r\n";

if (content.includes(introTarget) && !content.includes("racetrackIntroClip:")) {
  content = content.replace(introTarget, introReplacement);
  console.log("Added racetrackIntroClip to SequentialPathSetController");
} else {
  console.log("introVoiceOverClip already updated or not found");
}

// 2. Update Holding turn segments
const holdingTarget = 
`  - setName: Holding turn
    setButton: {fileID: 241751771}
    lineColor: {r: 1, g: 0, b: 0, a: 0.9529412}
    activeLineColor: {r: 1, g: 0.92, b: 0.016, a: 1}
    lineWidth: 2
    drawSpeed: 150
    isDottedLine: 1
    dotTexture: {fileID: 2800000, guid: bc724f149c9470743b3cec7cbd4606fc, type: 3}
    dotDensity: 10
    segments:
    - startPoint: {fileID: 1380254572}
      endPoint: {fileID: 1347306017}
      segmentType: 0
      curveControlPoint: {fileID: 0}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 0
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6
    - startPoint: {fileID: 1347306017}
      endPoint: {fileID: 388570152}
      segmentType: 1
      curveControlPoint: {fileID: 1566001437}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6
    - startPoint: {fileID: 388570152}
      endPoint: {fileID: 1977593761}
      segmentType: 0
      curveControlPoint: {fileID: 1566001437}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6
    - startPoint: {fileID: 1977593761}
      endPoint: {fileID: 1380254572}
      segmentType: 1
      curveControlPoint: {fileID: 199097610}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6`;

const holdingReplacement = 
`  - setName: Holding turn
    setButton: {fileID: 241751771}
    lineColor: {r: 1, g: 0, b: 0, a: 0.9529412}
    activeLineColor: {r: 1, g: 0.92, b: 0.016, a: 1}
    lineWidth: 2
    drawSpeed: 150
    isDottedLine: 1
    dotTexture: {fileID: 2800000, guid: bc724f149c9470743b3cec7cbd4606fc, type: 3}
    dotDensity: 10
    segments:
    - startPoint: {fileID: 1380254572}
      endPoint: {fileID: 1347306017}
      segmentType: 0
      curveControlPoint: {fileID: 0}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 0
      legUIText: "Aircraft flies inbound towards the fix (here, 250°) and initiates right turn of 180° (here, 070°)"
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: 32d3eb3ca6307244f9b6b408cb13e9fb, type: 3}
      defaultDuration: 6
    - startPoint: {fileID: 1347306017}
      endPoint: {fileID: 388570152}
      segmentType: 1
      curveControlPoint: {fileID: 1566001437}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: "Follows outbound track (070°) for 1 minute."
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: e02d442e322c050469000e468914a3c0, type: 3}
      defaultDuration: 6
    - startPoint: {fileID: 388570152}
      endPoint: {fileID: 1977593761}
      segmentType: 0
      curveControlPoint: {fileID: 1566001437}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: "Turns right by 180° to intercept final approach course (here, 250°)"
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: 1db71c1a99efa184f97dcaeeeb2b1bd8, type: 3}
      defaultDuration: 6
    - startPoint: {fileID: 1977593761}
      endPoint: {fileID: 1380254572}
      segmentType: 1
      curveControlPoint: {fileID: 199097610}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: "Primarily used for sequencing aircraft for landing."
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: a59b31454697e9044bd2df64966564c7, type: 3}
      defaultDuration: 6`;

const normalizedContent = content.replace(/\r\n/g, "\n");
const normalizedTarget = holdingTarget.replace(/\r\n/g, "\n");

if (!normalizedContent.includes(normalizedTarget)) {
  console.error("Holding turn target block not found in MainScene.unity!");
  process.exit(1);
}

const updatedContent = normalizedContent.replace(normalizedTarget, holdingReplacement.replace(/\r\n/g, "\n"));
fs.writeFileSync(scenePath, updatedContent.replace(/\n/g, "\r\n"), "utf8");
console.log("Successfully updated Holding turn in MainScene.unity!");
