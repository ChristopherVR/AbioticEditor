<script setup lang="ts">
import { computed, ref } from 'vue'
import { withBase } from 'vitepress'

const previews = [
  {
    title: 'Inventory', icon: 'pack', image: '11-player-inventory',
    alt: 'Backpack slots, equipped gear and the searchable item catalogue',
    heading: 'Repack your backpack',
    text: 'Search for an item, pick a slot and set the stack size. Repair worn equipment or transfer supplies to another world with the desktop app.',
    guide: 'transfer-items', link: 'Transfer items',
  },
  {
    title: 'Character', icon: 'vitals', image: '10-player-vitals',
    alt: 'Player vitals with controls for each limb and survival need',
    heading: 'Patch up your scientist',
    text: 'Heal injuries, refill hunger and thirst, or give a skill a few more levels. You can also change your appearance, traits and unlocked recipes.',
    guide: 'desktop-app#tune-up-a-player', link: 'Edit a player',
  },
  {
    title: 'World', icon: 'world', image: '20-world',
    alt: 'Container list and contents of a selected container in a region save',
    heading: 'Find your missing loot',
    text: 'Look inside containers across a region, recover dropped items and fix vehicles. Open the story save to review events, unlock traders or reorder mods.',
    guide: 'desktop-app#edit-a-world', link: 'Edit a world',
  },
  {
    title: '3D bases', icon: 'cube', image: '50-3d-view',
    alt: '3D view of a base with details for the selected piece',
    heading: 'Move in without unpacking',
    text: 'Choose a destination for your base and take the contents of your crates and benches with you. The desktop app draws models from your installed game.',
    guide: 'moving-bases', link: 'Move a base',
  },
]
const current = ref(0)
const preview = computed(() => previews[current.value])
const paused = ref(false)
const guides = [
  ['Desktop app tour', 'desktop-app'],
  ['Browser editor', 'browser-editor'],
  ['Bases and the 3D view', '3d-view'],
  ['Game Pass saves', 'game-pass'],
  ['Linux and Steam Deck', 'linux-local-host'],
  ['Steam achievements', 'steam-achievements'],
  ['Missing names or images', 'game-data'],
  ['Plugins and language packs', 'plugins'],
]
</script>

<template>
  <main class="landing">
    <section class="lab" :class="{ paused }" aria-labelledby="product">
      <div class="scene" aria-hidden="true">
        <img :src="withBase('/lab.webp')" fetchpriority="high" alt="">
        <div class="monitor"></div>
        <div class="solution"></div>
      </div>
      <div class="wrap">
        <div class="intro">
          <h1 id="product">Abiotic Editor</h1>
          <p>A free, fan-made save editor for <strong>Abiotic Factor</strong>. Restock your backpack, adjust your skills, and move your base in 3D.</p>
          <div class="actions">
            <a class="download" href="https://github.com/ChristopherVR/AbioticEditor/releases/latest">
              <svg aria-hidden="true" viewBox="0 0 20 20"><path d="M10 2v11m-5-5 5 5 5-5M3 13v4h14v-4"/></svg>
              Download app
            </a>
            <a :href="withBase('/app/')" target="_self">
              <svg aria-hidden="true" viewBox="0 0 20 20"><path d="M2 3h16v14H2zM2 7h16M5 5h1m1 0h1"/></svg>
              Open in browser
            </a>
          </div>
          <p class="privacy">
            <svg aria-hidden="true" viewBox="0 0 20 20"><path d="M10 2 3 5v5q0 5 7 8 7-3 7-8V5zM7 10l2 2 4-5"/></svg>
            Your saves stay on your computer.
          </p>
        </div>
        <button class="motion" type="button" :aria-label="paused ? 'Play animation' : 'Pause animation'" @click="paused = !paused">
          <svg aria-hidden="true" viewBox="0 0 20 20">
            <path :d="paused ? 'M5 3v14l11-7z' : 'M5 4h3v12H5zM12 4h3v12h-3z'"/>
          </svg>
        </button>
      </div>
    </section>

    <section class="wrap tour" aria-labelledby="explore">
      <div class="section-title">
        <h2 id="explore">Explore the editor</h2>
        <a :href="withBase('/guide/screenshots')">All screenshots <span aria-hidden="true">→</span></a>
      </div>
      <div class="tools" role="group" aria-label="Editor previews">
        <button v-for="(item, i) in previews" :key="item.icon" type="button"
                :aria-pressed="current === i" aria-controls="preview" @click="current = i">
          <img :src="withBase('/' + item.icon + '.svg')" alt="">
          {{ item.title }}
        </button>
      </div>
      <div id="preview" :key="preview.image" class="preview">
        <div>
          <h3>{{ preview.heading }}</h3>
          <p>{{ preview.text }}</p>
          <a :href="withBase('/guide/' + preview.guide)">{{ preview.link }} <span aria-hidden="true">→</span></a>
        </div>
        <a class="screen" :href="withBase('/screenshots/' + preview.image + '.png')" target="_blank" rel="noopener">
          <img :src="withBase('/screenshots/' + preview.image + '.png')" :alt="preview.alt" loading="lazy">
          <span>View full size ↗︎</span>
        </a>
      </div>
    </section>

    <div class="wrap help">
      <section aria-labelledby="first">
        <h2 id="first">Your first edit</h2>
        <ol>
          <li>Close the game or stop the server. Copy your world folder somewhere safe.</li>
          <li>Choose <strong>Open offline editor</strong> on desktop or open a folder or zip in your browser. Pick a player or region.</li>
          <li>Change one thing and press <strong>SAVE</strong>. Direct writes keep a rolling <code>.bak</code> copy. For a zip, press <strong>EXPORT</strong> too and copy the files back before playing.</li>
        </ol>
        <a :href="withBase('/guide/getting-started')">Downloads and save locations <span aria-hidden="true">→</span></a>
      </section>
      <section aria-labelledby="help">
        <h2 id="help">Player guides</h2>
        <nav aria-label="Player guides">
          <a v-for="[label, path] in guides" :key="path" :href="withBase('/guide/' + path)">{{ label }} <span aria-hidden="true">→</span></a>
        </nav>
      </section>
      <p class="live"><strong>Editing while you play?</strong> Live changes take effect immediately, with no editor backup or undo. Read the <a :href="withBase('/guide/live-editing')">live editing guide</a> before connecting.</p>
    </div>
  </main>
</template>

<style scoped src="./landing.css"></style>
