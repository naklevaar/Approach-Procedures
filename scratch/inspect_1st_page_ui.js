const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '347921'; // around line 347921
const lines = sceneContent.split('\n');
for (let i = 347915; i < 347950; i++) {
    console.log(`${i}: ${lines[i]}`);
}
