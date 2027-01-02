const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '194236'; // around line 194236
const lines = sceneContent.split('\n');
for (let i = 194230; i < 194245; i++) {
    console.log(`${i}: ${lines[i]}`);
}
