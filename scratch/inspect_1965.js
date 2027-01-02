const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '1965743761';
const idx = sceneContent.indexOf(`&${targetId}`);
if (idx !== -1) {
    console.log(sceneContent.substring(idx, idx + 400));
}
