const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const regex = /m_Script: {fileID: 11500000, guid: [a-f0-9]+, type: 3}[\s\S]*?m_Name: .*?MissedApproach/g;
// Or let's search for "MissedApproachFlightController"
let idx = 0;
while ((idx = sceneContent.indexOf('MissedApproachFlightController', idx)) !== -1) {
    console.log(`Found MissedApproachFlightController at char ${idx}:`);
    const start = Math.max(0, idx - 400);
    const end = Math.min(sceneContent.length, idx + 600);
    console.log(sceneContent.substring(start, end));
    idx += 30;
}
