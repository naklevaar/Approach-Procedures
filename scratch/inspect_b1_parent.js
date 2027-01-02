const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const idx = sceneContent.indexOf('&2121708479\n');
if (idx !== -1) {
    const block = sceneContent.substring(idx, idx + 800);
    console.log(block);
}
