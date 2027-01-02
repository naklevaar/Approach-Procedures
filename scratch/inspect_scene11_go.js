const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const idx = sceneContent.indexOf('&383491523\n');
if (idx !== -1) {
    console.log(sceneContent.substring(idx, idx + 1000));
}
