const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '6292697683092639565';
const idx = sceneContent.indexOf(`&${targetId}`);
if (idx !== -1) {
    console.log(sceneContent.substring(idx, idx + 800));
}
