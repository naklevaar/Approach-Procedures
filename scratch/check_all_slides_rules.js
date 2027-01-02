const fs = require('fs');
const path = require('path');

const slidesDir = 'Assets/Project Files/Scripts/ScriptableObjects/Scripts';
const files = fs.readdirSync(slidesDir).filter(f => f.endsWith('.asset') && (f.startsWith('Slide_') || f.startsWith('Scene_')));

files.sort();

for (const f of files) {
    const fullPath = path.join(slidesDir, f);
    const content = fs.readFileSync(fullPath, 'utf8');
    const ruleMatch = content.match(/nextButtonRule:\s*(\d+)/);
    const idMatch = content.match(/slideId:\s*(.+)/);
    const actionsMatch = content.match(/actions:([\s\S]*?)references:/);
    const actionsCount = actionsMatch ? (actionsMatch[1].match(/- rid:/g) || []).length : 0;
    
    // Check if any action has objectsToEnableOnSuccess
    const enableSuccess = content.includes('objectsToEnableOnSuccess');
    
    console.log(`${f.padEnd(16)} | ID: ${(idMatch ? idMatch[1] : 'none').padEnd(12)} | Rule: ${ruleMatch ? ruleMatch[1] : '?'} | Actions: ${actionsCount} | HasEnableSuccess: ${enableSuccess}`);
}
