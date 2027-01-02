const fs = require('fs');

const scenePath = 'Assets/Scenes/MainScene.unity';
let content = fs.readFileSync(scenePath, 'utf8');

function replaceTransformLocalPos(id, newLocalPosStr) {
    const marker = '&' + id + '\nTransform:';
    const idx = content.indexOf(marker);
    if (idx === -1) {
        console.error('Could not find Transform ID ' + id);
        return false;
    }
    const endHeader = content.indexOf('\n--- !u!', idx);
    let block = content.substring(idx, endHeader);
    
    // Replace m_LocalPosition: {x: ..., y: ..., z: ...}
    const reg = /m_LocalPosition: \{x: [^,]+, y: [^,]+, z: [^}]+\}/;
    if (!reg.test(block)) {
        console.error('m_LocalPosition regex failed for ID ' + id);
        return false;
    }
    block = block.replace(reg, newLocalPosStr);
    content = content.substring(0, idx) + block + content.substring(endHeader);
    console.log('Updated Transform ' + id + ' -> ' + newLocalPosStr);
    return true;
}

// 1. Waypoint 0 (1928256865): y was 4.6 -> now 24.6 (200 ft above runway)
replaceTransformLocalPos('1928256865', 'm_LocalPosition: {x: 0, y: 24.6, z: 113.3}');

// 2. Waypoint 1 (1621966412): y was 33.8 -> now 53.8
replaceTransformLocalPos('1621966412', 'm_LocalPosition: {x: 0, y: 53.8, z: 235.6}');

// 3. Waypoint 2 (533397411): y was 53.4 -> now 73.4
replaceTransformLocalPos('533397411', 'm_LocalPosition: {x: 0, y: 73.4, z: 363.7}');

// 4. Waypoint 3 (1054833653): y was 53.4 -> now 73.4
replaceTransformLocalPos('1054833653', 'm_LocalPosition: {x: 0, y: 73.4, z: 481}');

// 5. Aircraft (3270044545825218849): world y was 10.9 -> now 30.9
replaceTransformLocalPos('3270044545825218849', 'm_LocalPosition: {x: 575.7062, y: 30.9, z: -701.7}');

fs.writeFileSync(scenePath, content, 'utf8');
console.log('Successfully saved MainScene.unity with elevated Slide 11 waypoints.');
