/** Petits sons de synthèse. Rien ne sort tant que `enabled` est faux. */
export class Sound {
  #ctx = null;
  #noise = null;

  constructor(enabled) { this.enabled = enabled; }

  /** À appeler depuis un geste de la personne. */
  unlock() {
    if (!this.enabled || this.#ctx) return;
    try {
      this.#ctx = new AudioContext();
      const size = this.#ctx.sampleRate;
      this.#noise = this.#ctx.createBuffer(1, size, size);
      const data = this.#noise.getChannelData(0);
      for (let i = 0; i < size; i += 1) data[i] = Math.random() * 2 - 1;
    } catch {
      this.enabled = false;
    }
  }

  #gain(volume, length, at) {
    const g = this.#ctx.createGain();
    g.gain.setValueAtTime(volume, at);
    g.gain.exponentialRampToValueAtTime(0.0001, at + length);
    g.connect(this.#ctx.destination);
    return g;
  }

  tone(from, to, length, { type = 'triangle', volume = 0.12, delay = 0 } = {}) {
    if (!this.enabled || !this.#ctx) return;
    const at = this.#ctx.currentTime + delay;
    const o = this.#ctx.createOscillator();
    o.type = type;
    o.frequency.setValueAtTime(from, at);
    o.frequency.exponentialRampToValueAtTime(to, at + length);
    o.connect(this.#gain(volume, length, at));
    o.start(at);
    o.stop(at + length);
  }

  hiss(length, cutoff, volume = 0.14) {
    if (!this.enabled || !this.#ctx) return;
    const at = this.#ctx.currentTime;
    const source = this.#ctx.createBufferSource();
    source.buffer = this.#noise;
    const filter = this.#ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(cutoff, at);
    filter.connect(this.#gain(volume, length, at));
    source.connect(filter);
    source.start(at, Math.random() * 0.5);
    source.stop(at + length);
  }

  react(e) {
    const chord = (notes) => notes.forEach((n, i) => this.tone(n, n, 0.32, { volume: 0.1, delay: i * 0.09 }));
    ({
      swing: () => e.index === 0 && this.hiss(0.1, 1800, 0.05),
      hit: () => { this.tone(e.weak ? 420 : 240, e.weak ? 160 : 90, 0.12, { volume: e.weak ? 0.15 : 0.08 }); },
      clang: () => this.tone(1500, 1100, 0.09, { type: 'square', volume: 0.03 }),
      bounce: () => this.tone(500 + e.count * 220, 700 + e.count * 220, 0.08, { volume: 0.08 }),
      flowerHit: () => this.tone(320, 480, 0.14, { volume: 0.12 }),
      flowerDown: () => this.tone(520, 130, 0.5, { volume: 0.14 }),
      sunFull: () => chord([660, 880]),
      windup: () => this.tone(110, 180, 0.4, { type: 'sawtooth', volume: 0.06 }),
      dash: () => this.hiss(0.6, 700, 0.2),
      sweep: () => this.hiss(0.25, 1200, 0.18),
      roar: () => { this.tone(180, 55, 0.9, { type: 'sawtooth', volume: 0.14 }); this.hiss(0.8, 500, 0.16); },
      emerge: () => { this.tone(140, 45, 0.9, { type: 'sawtooth', volume: 0.14 }); this.hiss(0.9, 600, 0.2); },
      stun: () => { this.hiss(0.35, 900, 0.24); this.tone(200, 60, 0.4, { volume: 0.18 }); },
      break: () => { this.hiss(0.6, 5000, 0.24); this.tone(900, 90, 0.5, { type: 'square', volume: 0.08 }); chord([523, 659, 784]); },
      splash: () => this.hiss(0.2, 900, 0.08),
      hurt: () => e.index === 0 && this.tone(200, 80, 0.2, { type: 'sawtooth', volume: 0.1 }),
      down: () => this.tone(300, 60, 0.6, { volume: 0.12 }),
      revive: () => chord([440, 660]),
      super: () => e.index === 0 && chord([392, 523, 784]),
      bet: () => (e.won ? chord([523, 784, 1046]) : this.tone(200, 120, 0.3)),
      scrap: () => this.tone(900, 1400, 0.07, { volume: 0.06 }),
      cactus: () => chord([587, 740]),
      pop: () => this.tone(700, 200, 0.14, { volume: 0.12 }),
      stage: () => (e.stage === 'won' ? chord([523, 659, 784, 1046]) : e.stage === 'lost' && chord([330, 262, 196])),
    })[e.type]?.();
  }
}
