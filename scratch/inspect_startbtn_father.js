const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '1990452087';
const idx = sceneContent.indexOf(`&${targetId}`);
if (idx !== -1) {
    console.log(sceneContent.substring(idx, idx + 600));
}
