const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '2184991664675498656';
const idx = sceneContent.indexOf(`&${targetId}`);
if (idx !== -1) {
    console.log(sceneContent.substring(idx + 500, idx + 1500));
}
