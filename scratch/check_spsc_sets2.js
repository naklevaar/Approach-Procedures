const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const idx = sceneContent.indexOf('m_Name: SequentialPathSetController\n');
if (idx !== -1) {
    const start = idx + 3500;
    const end = Math.min(sceneContent.length, idx + 8000);
    console.log(sceneContent.substring(start, end));
}
