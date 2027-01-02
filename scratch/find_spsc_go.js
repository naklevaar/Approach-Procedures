const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const idx = sceneContent.indexOf('m_Name: SequentialPathSetController\n');
if (idx !== -1) {
    const start = Math.max(0, idx - 300);
    const end = Math.min(sceneContent.length, idx + 200);
    console.log(sceneContent.substring(start, end));
} else {
    console.log('Not found');
}
