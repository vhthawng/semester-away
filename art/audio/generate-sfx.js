// Tổng hợp các tiếng ngắn của game. Chạy từ gốc kho: node art/audio/generate-sfx.js
const fs = require('fs');
const path = require('path');
const RATE = 44100;
const OUT = path.join('src', 'Assets', 'Game', 'Resources', 'Audio', 'Sfx');

let seed = 7;
const noise = () => { seed = (seed * 16807) % 2147483647; return seed / 1073741823.5 - 1; };

function write(name, seconds, sample) {
  const count = Math.floor(seconds * RATE);
  const wav = Buffer.alloc(44 + count * 2);
  wav.write('RIFF', 0); wav.writeUInt32LE(36 + count * 2, 4); wav.write('WAVEfmt ', 8);
  wav.writeUInt32LE(16, 16); wav.writeUInt16LE(1, 20); wav.writeUInt16LE(1, 22);
  wav.writeUInt32LE(RATE, 24); wav.writeUInt32LE(RATE * 2, 28); wav.writeUInt16LE(2, 32); wav.writeUInt16LE(16, 34);
  wav.write('data', 36); wav.writeUInt32LE(count * 2, 40);
  for (let i = 0; i < count; i++) {
    const t = i / RATE;
    const fade = Math.min(1, t / 0.003, (seconds - t) / 0.008);
    wav.writeInt16LE(Math.round(Math.max(-1, Math.min(1, sample(t) * fade)) * 32767), 44 + i * 2);
  }
  fs.writeFileSync(path.join(OUT, name + '.wav'), wav);
}

// Bước chân: tiếng nhiễu đã lọc bớt âm cao, kèm một nhịp trầm của gót.
[[0.10, 118], [0.16, 104], [0.12, 132], [0.20, 96]].forEach(([tone, thump], i) => {
  let low = 0;
  write('footstep_' + (i + 1), 0.11, t => {
    low += (noise() - low) * tone;
    return low * Math.exp(-t * 48) * 0.9 + Math.sin(2 * Math.PI * thump * t) * Math.exp(-t * 60) * 0.35;
  });
});

const note = (f, t, start, decay) => t < start ? 0
  : (Math.sin(2 * Math.PI * f * (t - start)) + 0.25 * Math.sin(4 * Math.PI * f * (t - start))) * Math.exp(-(t - start) * decay);

write('ui_click', 0.07, t => note(880, t, 0, 70) * 0.35);
write('quest_done', 0.55, t => (note(523.25, t, 0, 9) + note(659.25, t, 0.09, 9) + note(783.99, t, 0.18, 7)) * 0.28);
write('memory', 1.3, t => (note(659.25, t, 0, 4) + note(987.77, t, 0.14, 4) + note(1318.5, t, 0.28, 3)) * 0.22);
