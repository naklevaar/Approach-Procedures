const fs = require('fs');
const dir = 'Assets/Project Files/Scripts/ScriptableObjects/Scripts';
const order = [
    'Slide_001.asset', 'Slide_002.asset', 'Slide_003.asset', 'Slide_004.asset', 'Slide_005.asset',
    'Scene_06.asset', 'Scene_07.asset', 'Slide_008.asset', 'Scene_09.asset', 'Scene_10.asset',
    'Scene_11.asset', 'Scene_12.asset', 'Scene_13.asset'
];

order.forEach((f, idx) => {
    const text = fs.readFileSync(dir + '/' + f, 'utf8');
    const slideId = text.match(/slideId: ([^\n]+)/)?.[1] || f;
    const rule = text.match(/nextButtonRule: ([^\n]+)/)?.[1];
    
    // Panels to enable
    const pEnableMatch = text.match(/panelsToEnable:([\s\S]*?)(?=panelsToDisable:)/);
    const pEnables = pEnableMatch ? pEnableMatch[1].split('\n').filter(l => l.trim().startsWith('-')).map(l => l.replace('-', '').trim()) : [];
    
    // Panels to disable
    const pDisableMatch = text.match(/panelsToDisable:([\s\S]*?)(?=defaultInstruction:)/);
    const pDisables = pDisableMatch ? pDisableMatch[1].split('\n').filter(l => l.trim().startsWith('-')).map(l => l.replace('-', '').trim()) : [];
    
    // Action types
    const actionTypes = [...text.matchAll(/type: \{class: ([^,]+), ns: ([^,]+), asm: ([^}]+)\}/g)].map(m => m[1]);
    
    console.log(`[Slide ${idx+1}] ${f} (${slideId}):`);
    console.log(`   Enable: [${pEnables.join(', ')}]`);
    console.log(`   Disable: [${pDisables.join(', ')}]`);
    console.log(`   NextRule: ${rule}, Actions: [${actionTypes.join(', ')}]`);
    console.log('');
});
