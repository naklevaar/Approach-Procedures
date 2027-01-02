const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const idx = sceneContent.indexOf('&383491524\n');
if (idx !== -1) {
    console.log(sceneContent.substring(idx + 350, idx + 800));
}
