const fs = require('fs');
const content = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find any GameObject with "Skip" in its name
const regex = /--- !u!1 &(\d+)[\s\S]*?m_Name: ([^\n]*[Ss]kip[^\n]*)/g;
let m;
while ((m = regex.exec(content)) !== null) {
    console.log(`Found Skip object: ID=${m[1]}, Name=${m[2]}`);
}
