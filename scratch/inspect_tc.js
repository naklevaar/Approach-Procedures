const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find TutorialController in scene
const tcRegex = /--- !u!114 &(\d+)[\s\S]*?m_Script: {fileID: 11500000, guid: [a-f0-9]+, type: 3}[\s\S]*?m_Name: (.*?)[\s\S]*?(?=--- !u!|$)/g;

// Let's find TutorialController
const lines = sceneContent.split('\n');
console.log('Total scene lines:', lines.length);

// Search for TutorialController
for (let i = 0; i < lines.length; i++) {
    if (lines[i].includes('TutorialController')) {
        console.log(`Found TutorialController at line ${i}:`);
        for (let j = Math.max(0, i - 10); j < Math.min(lines.length, i + 40); j++) {
            console.log(`${j}: ${lines[j]}`);
        }
        break;
    }
}
