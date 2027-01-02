const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetName = 'Scene_11_UI_text_Panel';
const idx = sceneContent.indexOf(targetName);

if (idx !== -1) {
    console.log(`Found ${targetName} at index ${idx}:`);
    const start = Math.max(0, idx - 400);
    const end = Math.min(sceneContent.length, idx + 2000);
    console.log(sceneContent.substring(start, end));
} else {
    console.log(`Not found: ${targetName}`);
}
