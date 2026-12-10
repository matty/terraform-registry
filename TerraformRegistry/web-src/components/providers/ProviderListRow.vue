<script setup lang="ts">
import type { TerraformProvider } from "~/composables/useProviders";
import { useProviderIdentity } from "~/composables/useProviderIdentity";

const props = defineProps<{
  provider: TerraformProvider;
}>();

const { providerIdentity } = useProviderIdentity();
const requestUrl = useRequestURL();

const identity = computed(() => providerIdentity(props.provider.type));

const providerRoute = computed(
  () => `/providers/${props.provider.namespace}/${props.provider.type}`
);

const title = computed(
  () => props.provider.display_name?.trim() || props.provider.type
);

const coordinate = computed(
  () => `${props.provider.namespace}/${props.provider.type}`
);

// The full string an engineer pastes into required_providers' `source`.
const providerSource = computed(() => {
  const host = requestUrl.host || "registry.example.com";
  return `${host}/${props.provider.namespace}/${props.provider.type}`;
});

const versionCount = computed(() => props.provider.version_count ?? 0);

const publishedLabel = computed(() => {
  if (!props.provider.last_published_at) return "Not released";
  const parsed = new Date(props.provider.last_published_at);
  if (Number.isNaN(parsed.getTime())) return "Unknown";

  return parsed.toLocaleDateString("en-US", {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
});

const copied = ref(false);
let copyResetTimer: ReturnType<typeof setTimeout> | undefined;

const copySource = async () => {
  try {
    await navigator.clipboard.writeText(providerSource.value);
    copied.value = true;
    clearTimeout(copyResetTimer);
    copyResetTimer = setTimeout(() => {
      copied.value = false;
    }, 1600);
  } catch (err) {
    console.error("Could not copy provider source:", err);
  }
};

onBeforeUnmount(() => clearTimeout(copyResetTimer));
</script>

<template>
  <NuxtLink
    :to="providerRoute"
    class="group block px-5 py-3 transition-colors hover:bg-neutral-800/40 focus-visible:bg-neutral-800/40 focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-inset focus-visible:ring-neutral-600"
  >
    <div class="flex gap-3.5">
      <span
        class="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-neutral-800/70 ring-1 ring-inset ring-neutral-700/60 transition group-hover:ring-neutral-600"
      >
        <UIcon
          :name="identity.icon"
          class="text-lg"
          :style="{ color: identity.color }"
        />
      </span>

      <div class="min-w-0 flex-1">
        <div class="module-row-grid">
          <h3
            class="truncate font-medium text-neutral-100 transition-colors group-hover:text-white"
          >
            {{ title }}
          </h3>

          <span class="hidden truncate text-sm text-neutral-400 sm:block">
            {{ provider.namespace }}
          </span>

          <span
            v-if="provider.latest_version"
            class="inline-flex items-center justify-self-start rounded-md border border-neutral-700/70 bg-neutral-800/50 px-1.5 py-0.5 font-mono text-xs text-neutral-200 tabular-nums"
          >
            v{{ provider.latest_version }}
          </span>
          <span v-else class="text-xs text-neutral-600">—</span>

          <span
            class="hidden text-right text-sm tabular-nums lg:block"
            :class="versionCount > 1 ? 'text-neutral-400' : 'text-neutral-600'"
          >
            {{ versionCount }}
          </span>

          <span
            class="hidden text-right text-sm tabular-nums lg:block"
            :class="provider.last_published_at ? 'text-neutral-500' : 'text-neutral-600'"
          >
            {{ publishedLabel }}
          </span>

          <UIcon
            name="i-lucide-chevron-right"
            class="text-neutral-700 transition-all group-hover:translate-x-0.5 group-hover:text-neutral-400"
          />
        </div>

        <div class="mt-0.5 flex min-w-0 items-baseline gap-2">
          <!-- The coordinate doubles as the copy control, so nothing shifts on hover. -->
          <button
            type="button"
            class="shrink-0 rounded font-mono text-xs text-neutral-500 transition hover:text-neutral-300 focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-neutral-600"
            :title="copied ? 'Copied' : `Copy ${providerSource}`"
            :aria-label="copied ? 'Source copied' : `Copy source ${providerSource}`"
            @click.stop.prevent="copySource"
          >
            {{ coordinate }}<UIcon
              :name="copied ? 'i-lucide-check' : 'i-lucide-copy'"
              class="ms-1.5 inline-block align-[-0.1em] transition-colors"
              :class="copied ? 'text-neutral-300' : 'text-neutral-700'"
            />
          </button>
          <span class="hidden text-neutral-700 sm:inline">·</span>
          <p class="hidden truncate text-sm text-neutral-400 sm:block">
            {{ provider.description || "No description" }}
          </p>
        </div>
      </div>
    </div>
  </NuxtLink>
</template>
