const fs = require("fs");

const scenePath = "Assets/Scenes/MainScene.unity";
let content = fs.readFileSync(scenePath, "utf8");

const targetBlock = 
`  - setName: Base turn
    setButton: {fileID: 777618967}
    lineColor: {r: 1, g: 0, b: 0, a: 0.9529412}
    activeLineColor: {r: 1, g: 0.92, b: 0.016, a: 1}
    lineWidth: 2
    drawSpeed: 150
    isDottedLine: 1
    dotTexture: {fileID: 2800000, guid: bc724f149c9470743b3cec7cbd4606fc, type: 3}
    dotDensity: 10
    segments:
    - startPoint: {fileID: 680679082}
      endPoint: {fileID: 854806067}
      segmentType: 0
      curveControlPoint: {fileID: 0}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 0
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6
    - startPoint: {fileID: 854806067}
      endPoint: {fileID: 1789547056}
      segmentType: 1
      curveControlPoint: {fileID: 1222066713}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6
    - startPoint: {fileID: 1789547056}
      endPoint: {fileID: 680679082}
      segmentType: 0
      curveControlPoint: {fileID: 1222066713}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: 
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 0}
      defaultDuration: 6`;

const replacementBlock = 
`  - setName: Base turn
    setButton: {fileID: 777618967}
    lineColor: {r: 1, g: 0, b: 0, a: 0.9529412}
    activeLineColor: {r: 1, g: 0.92, b: 0.016, a: 1}
    lineWidth: 2
    drawSpeed: 150
    isDottedLine: 1
    dotTexture: {fileID: 2800000, guid: bc724f149c9470743b3cec7cbd4606fc, type: 3}
    dotDensity: 10
    segments:
    - startPoint: {fileID: 680679082}
      endPoint: {fileID: 854806067}
      segmentType: 0
      curveControlPoint: {fileID: 0}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 0
      legUIText: "A/C flies outbound on designated course (here, 110°)"
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: 88122f822ab6e174fa369cb6211afaec, type: 3}
      defaultDuration: 6
    - startPoint: {fileID: 854806067}
      endPoint: {fileID: 1789547056}
      segmentType: 1
      curveControlPoint: {fileID: 1222066713}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: "Turns towards the inbound course or final approach course (here, 250°) while maintaining altitude. (untimed)"
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: 3f2459ad49667e944b313271854b6297, type: 3}
      defaultDuration: 6
    - startPoint: {fileID: 1789547056}
      endPoint: {fileID: 680679082}
      segmentType: 0
      curveControlPoint: {fileID: 1222066713}
      curveOffset: {x: 0, y: 0, z: 0}
      curveResolution: 60
      legUIText: "On interception, the aircraft is configured for landing and the approach is flown as per the published gradient."
      leg3DText: {fileID: 0}
      voiceOverClip: {fileID: 8300000, guid: 6ae14ddf0bc604b40a572f8c8a19bc5d, type: 3}
      defaultDuration: 6`;

const normalizedContent = content.replace(/\r\n/g, "\n");
const normalizedTarget = targetBlock.replace(/\r\n/g, "\n");

if (!normalizedContent.includes(normalizedTarget)) {
  console.error("Target block not found in MainScene.unity!");
  process.exit(1);
}

const updatedContent = normalizedContent.replace(normalizedTarget, replacementBlock.replace(/\r\n/g, "\n"));
fs.writeFileSync(scenePath, updatedContent.replace(/\n/g, "\r\n"), "utf8");
console.log("Successfully updated Base turn in MainScene.unity!");
