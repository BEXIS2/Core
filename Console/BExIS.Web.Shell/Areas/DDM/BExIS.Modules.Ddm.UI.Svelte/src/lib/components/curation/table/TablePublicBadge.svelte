<script lang="ts">
	import Fa from 'svelte-fa';
	import { faGlobe, faLock } from '@fortawesome/free-solid-svg-icons';

	export let value: { isPublic: boolean; hasPublicVersion: boolean };
</script>

{#if value?.isPublic}
	<span class="badge variant-soft-success text-xs mt-3" title="Latest version is public">
		<Fa icon={faGlobe} class="mr-1 inline-block" />Public
	</span>
{:else if value?.hasPublicVersion}
	<span class="badge variant-soft-warning text-xs mt-3" title="An older version is public, but the latest is not">
		<Fa icon={faGlobe} class="mr-1 inline-block" />Was public
	</span>
{:else}
	<span class="badge variant-soft-surface text-xs mt-3" title="No public version">
		<Fa icon={faLock} class="mr-1 inline-block opacity-40" />Private
	</span>
{/if}
