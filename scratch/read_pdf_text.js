const fs = require('fs');
const zlib = require('zlib');

const buf = fs.readFileSync('C:/Users/affan/.gemini/antigravity-ide/brain/63383475-6383-4728-88e9-67bfd2414239/.user_uploaded/media_1792476083796.pdf');

// Find all FlateDecode streams and decompress them
let text = '';
let pos = 0;

while ((pos = buf.indexOf('stream', pos)) !== -1) {
    let start = pos + 6;
    if (buf[start] === 0x0d && buf[start+1] === 0x0a) start += 2;
    else if (buf[start] === 0x0a) start += 1;
    
    let end = buf.indexOf('endstream', start);
    if (end === -1) break;
    
    // Trim trailing \r\n
    let streamBuf = buf.slice(start, end);
    if (streamBuf[streamBuf.length - 1] === 0x0a) streamBuf = streamBuf.slice(0, -1);
    if (streamBuf[streamBuf.length - 1] === 0x0d) streamBuf = streamBuf.slice(0, -1);
    
    try {
        const decompressed = zlib.inflateSync(streamBuf);
        text += decompressed.toString('utf-8') + '\n';
    } catch(e) {
        // Not compressed with flate or plain text
        text += streamBuf.toString('utf-8') + '\n';
    }
    
    pos = end + 9;
}

// Search for slide 12, 12, Scene 12, 3.14, etc.
fs.writeFileSync('scratch/pdf_text.txt', text);
console.log('Decompressed text length:', text.length);

const lines = text.split('\n');
for (let i = 0; i < lines.length; i++) {
    if (lines[i].includes('12') || lines[i].includes('Slide') || lines[i].includes('Scene') || lines[i].includes('Approach Chart') || lines[i].includes('Chart')) {
        console.log(`L${i}: ${lines[i].substring(0, 120)}`);
    }
}
