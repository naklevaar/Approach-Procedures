const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const idx = sceneContent.indexOf('&486405917\n');
if (idx !== -1) {
    console.log(sceneContent.substring(idx, idx + 800));
}
