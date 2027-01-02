const fs = require('fs');
const path = require('path');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');
const slidesDir = 'Assets/Project Files/Scripts/ScriptableObjects/Scripts';
const files = fs.readdirSync(slidesDir).filter(f => f.endsWith('.asset'));

const panelsToEnable = new Set();
for (const f of files) {
    const content = fs.readFileSync(path.join(slidesDir, f), 'utf8');
    const match = content.match(/panelsToEnable:([\s\S]*?)panelsToDisable:/);
    if (match) {
        const lines = match[1].split('\n');
        for (const line of lines) {
            const m = line.match(/-\s*(.+)/);
            if (m && m[1].trim()) {
                panelsToEnable.add(m[1].trim());
            }
        }
    }
}

console.log('Panels to enable across all slides:');
for (const p of panelsToEnable) {
    // Check if this object is in the scene and its m_IsActive
    const tutObjMatch = sceneContent.match(new RegExp(`objectId: ${p.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\n`));
    let isActive = 'Not TutorialObject';
    if (tutObjMatch) {
        // Find preceding GameObject
        const sub = sceneContent.substring(Math.max(0, tutObjMatch.index - 800), tutObjMatch.index);
        const goMatch = sub.match(/m_IsActive:\s*(\d+)/g);
        if (goMatch) {
            isActive = goMatch[goMatch.length - 1];
        }
    }
    console.log(`- ${p.padEnd(35)} : ${isActive}`);
}
