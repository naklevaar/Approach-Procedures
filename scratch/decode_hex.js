const fs = require('fs');

const hex = '0026 004B 0044 0055 0057 0003 0045 0058 0057 0057 0052 0051 0056 0003 013A 0003 0033 004F 0044 0051 0003 0012 0003 0029 0052 0055 0050 0003 0012 0003 0033 0055 0052 0049 004C 004F 0048 001E 0003 0049 004C 005B 0003 005A 0055 0052 0051 004A 0003 004F 0044 0045 0048 004F 0056';

// Let's decode based on ascii offset or known chars:
// 'C' is 0x43. 0x0026 + 0x1D = 0x43?
// 0x004B + 0x1D = 0x68 ('h')
// 0x0044 + 0x1D = 0x61 ('a')
// 0x0055 + 0x1D = 0x72 ('r')
// 0x0057 + 0x1D = 0x74 ('t')
// 0x0003 + 0x1D = 0x20 (' ')!
// So offset is exactly +0x1D (29 decimal)!!

const parts = hex.split(' ');
let decoded = '';
for (const p of parts) {
    const val = parseInt(p, 16);
    if (val === 0x013A) {
        decoded += ':';
    } else if (val === 0x0012) {
        decoded += '/';
    } else if (val === 0x001E) {
        decoded += ';';
    } else {
        decoded += String.fromCharCode(val + 0x1D);
    }
}
console.log('Decoded:', decoded);
