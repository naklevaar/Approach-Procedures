const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find 6373695498247622672
const targetId = '6373695498247622672';
const idx = sceneContent.indexOf(`&${targetId}`);
if (idx !== -1) {
    console.log(sceneContent.substring(idx, idx + 2000));
} else {
    console.log('Not found');
}
