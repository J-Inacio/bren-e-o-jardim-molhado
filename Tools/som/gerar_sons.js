const fs = require('fs');
const path = require('path');
const RATE = 22050;
const OUT = path.join(__dirname, '..', '..', 'Assets', '_Project', 'Audio');
fs.mkdirSync(OUT, { recursive: true });

let seed = 7;
const noise = () => ((seed = (seed * 16807) % 2147483647) / 2147483647) * 2 - 1;
const buf = s => new Float64Array(Math.round(s * RATE));
const freq = semis => 440 * Math.pow(2, semis / 12);

function tone(out, start, dur, f0, f1, vol, wave = 'sine', decay = 3) {
  const a = Math.round(start * RATE), n = Math.round(dur * RATE);
  let ph = 0;
  for (let i = 0; i < n; i++) {
    const t = i / n;
    ph += (f0 + (f1 - f0) * t) / RATE;
    const s = wave === 'square' ? (ph % 1 < 0.5 ? 1 : -1) * 0.5
      : wave === 'tri' ? 4 * Math.abs((ph % 1) - 0.5) - 1 : Math.sin(2 * Math.PI * ph);
    const env = Math.min(1, i / (RATE * 0.004)) * Math.exp(-decay * t) * Math.min(1, (n - i) / (RATE * 0.005));
    out[(a + i) % out.length] += s * env * vol;
  }
}

function hiss(out, start, dur, vol, smooth, decay = 4) {
  const a = Math.round(start * RATE), n = Math.round(dur * RATE);
  let y = 0;
  for (let i = 0; i < n; i++) {
    y += (noise() - y) * smooth;
    out[(a + i) % out.length] += y * vol * Math.exp(-decay * i / n) * Math.min(1, i / 60);
  }
}

function box(out, start, semis, vol) {
  const f = freq(semis);
  tone(out, start, 1.1, f, f, vol, 'sine', 5);
  tone(out, start, 0.5, f * 3, f * 3, vol * 0.25, 'sine', 8);
  tone(out, start, 0.2, f * 5.4, f * 5.4, vol * 0.12, 'sine', 9);
}

function save(name, data) {
  let peak = 0;
  for (const v of data) peak = Math.max(peak, Math.abs(v));
  const k = peak > 0.95 ? 0.95 / peak : 1;
  const b = Buffer.alloc(44 + data.length * 2);
  b.write('RIFF', 0); b.writeUInt32LE(36 + data.length * 2, 4); b.write('WAVEfmt ', 8);
  b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22);
  b.writeUInt32LE(RATE, 24); b.writeUInt32LE(RATE * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34);
  b.write('data', 36); b.writeUInt32LE(data.length * 2, 40);
  data.forEach((v, i) => b.writeInt16LE(Math.round(v * k * 32767), 44 + i * 2));
  fs.writeFileSync(path.join(OUT, name + '.wav'), b);
}

function make(name, seconds, fn) { const o = buf(seconds); fn(o); save(name, o); }

make('pulo', 0.18, o => tone(o, 0, 0.18, 320, 720, 0.45, 'square', 3));
make('pouso', 0.12, o => { hiss(o, 0, 0.12, 0.7, 0.12, 6); tone(o, 0, 0.1, 140, 70, 0.4, 'sine', 4); });
make('dano', 0.35, o => { tone(o, 0, 0.35, 420, 110, 0.5, 'square', 3); hiss(o, 0, 0.15, 0.4, 0.5); });
make('coleta', 0.3, o => { box(o, 0, 12, 0.4); box(o, 0.07, 19, 0.4); });
make('usar_item', 0.3, o => { tone(o, 0, 0.3, 200, 900, 0.4, 'tri', 2); hiss(o, 0, 0.2, 0.25, 0.3); });
make('captura', 0.9, o => { tone(o, 0, 0.9, 220, 55, 0.5, 'tri', 2); tone(o, 0, 0.9, 233, 58, 0.4, 'tri', 2); hiss(o, 0, 0.6, 0.5, 0.05, 3); });
make('checkpoint', 0.7, o => { box(o, 0, 3, 0.4); box(o, 0.12, 7, 0.4); box(o, 0.24, 15, 0.4); });
make('fim_fase', 1.6, o => [3, 7, 10, 15, 19].forEach((n, i) => box(o, i * 0.16, n, 0.4)));
make('botao', 0.07, o => tone(o, 0, 0.07, 660, 880, 0.3, 'tri', 2));
make('derrota', 0.25, o => { tone(o, 0, 0.2, 520, 180, 0.45, 'square', 4); hiss(o, 0, 0.08, 0.3, 0.4); });
make('batimento', 0.8, o => { tone(o, 0, 0.14, 70, 45, 0.9, 'sine', 4); tone(o, 0.18, 0.14, 60, 40, 0.65, 'sine', 4); });
make('chuva', 4, o => {
  let y = 0, z = 0;
  for (let i = 0; i < o.length; i++) { const w = noise(); y += (w - y) * 0.35; z += (y - z) * 0.02; o[i] = (y - z) * 0.3; }
  const n = Math.round(0.2 * RATE);
  for (let i = 0; i < n; i++) { const k = i / n; o[i] = o[i] * k + o[o.length - n + i] * (1 - k); }
});

const melody = [0, 3, 7, 3, 5, 3, 2, null, -2, 2, 5, 2, 3, 2, 0, null,
                0, 3, 7, 12, 10, 7, 8, null, 7, 5, 3, 2, 0, null, -5, null];
const bass = [-12, -16, -17, -12, -12, -16, -14, -12];

function song(name, beat, chase) {
  make(name, melody.length * beat, o => {
    melody.forEach((n, i) => { if (n !== null) box(o, i * beat, n + (chase ? 0 : 0), 0.3); });
    bass.forEach((n, i) => box(o, i * 4 * beat, n, 0.22));
    if (chase) for (let i = 0; i < melody.length * 2; i++) {
      tone(o, i * beat / 2, beat / 2, freq(bass[Math.floor(i / 8)] - 12), freq(bass[Math.floor(i / 8)] - 12), 0.18, 'square', 4);
      if (i % 2 === 1) hiss(o, i * beat / 2, 0.05, 0.25, 0.8, 5);
    }
  });
}
song('musica_exploracao', 0.42, false);
song('musica_perseguicao', 0.24, true);

console.log('OK: ' + fs.readdirSync(OUT).filter(f => f.endsWith('.wav')).length + ' sons em ' + OUT);
