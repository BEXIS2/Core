<script lang="ts">
	import Fa from 'svelte-fa';
	import { faTag } from '@fortawesome/free-solid-svg-icons';

	export let value: { hasRelease: boolean; isLatestReleased: boolean };
</script>

{#if value?.isLatestReleased}
	<span class="badge variant-soft-success text-xs mt-3" title="Latest version has a released tag">
		<Fa icon={faTag} class="mr-1 inline-block" />Released
	</span>
{:else if value?.hasRelease}
	<span class="badge variant-soft-warning text-xs mt-3" title="An older version has a released tag, but the latest does not">
		<Fa icon={faTag} class="mr-1 inline-block" />Was released
	</span>
{:else}
	<span class="badge variant-soft-surface text-xs mt-3" title="No released tag on any version">
		<Fa icon={faTag} class="mr-1 inline-block opacity-40" />None
	</span>
{/if}
