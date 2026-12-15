<script>
	import { onMount, onDestroy } from 'svelte';

	import { Alert, Spinner } from '@bexis2/bexis2-core-ui';
	import { fade } from 'svelte/transition';

	import { hooksStatus } from '../../routes/edit/stores';

	import Fa from 'svelte-fa';
	import { faLock } from '@fortawesome/free-solid-svg-icons';

	import TimeDuration from '$lib/components/utils/TimeDuration.svelte';
	import { cutMessage } from '$lib/components/utils/messageUtils';

	export let name;
	export let displayName;
	export let content = 9;
	export let visible = true;
	export let status = 0;
	export let color = '';

	$: error = [];
	$: success = null;
	$: warnings = [];

	$: date = '';

	$: active = false;
	$: wait = false;
	
	let timer;
	$: if (success) {
		// Clear any existing active timer to reset the 3-second clock if a new message arrives
		clearTimeout(timer);
		
		timer = setTimeout(() => {
			success = null;
		}, 3000); // 3000 milliseconds = 3 seconds
	}


	let unsubHooksStatus;

	onMount(async () => {
		//active = setActive(status);
		unsubHooksStatus = hooksStatus.subscribe((h) => {
			if (h[name] != undefined) {
				setStatus(h[name]);
			}
		});
		error = [];
		success = null;
		warnings = [];
	});

	onDestroy(() => {
		if (unsubHooksStatus) {
			unsubHooksStatus();
		}
	});

	function errorHandler(e) {
		resetInformations();
		error = e.detail.messages.filter((item) => item != null &&	item != undefined &&	item != '');

	}

	function successHandler(e) {
		resetInformations();
		success = e.detail.text;
	}

	function warningHandler(e) {
		resetInformations();
		warnings[0] = e.detail.text;
	}

	function dateHandler(e) {
		date = e.detail.lastModification;
	}

	function resetInformations() {
		error = [];
		warnings = [];
		success = null;
	}

	// visibility
	function setStatus(status) {
		if (status == 0 || status == 1 || status == 5) {
			// disabled || access denied || inactive
			active = false;
		} else {
			active = true; // every other status enable the hook
		}

		wait = status == 6 ? true : false; // wait for something

		if (wait) {
			resetAlerts();
		}
	}

	function resetAlerts() {
		error = [];
		success = null;
		warnings = [];
	}
</script>

{#if visible && active}
	<div class="flex p-5 m-2 gap-5">
		<div class="flex-none w-48">
			<h4 class="h4">{displayName}</h4>
			<div class="text-sm py-2">
				{#if date}
					<TimeDuration milliseconds={new Date(date)} />
				{/if}
			</div>
		</div>
		<div class="grow space-y-2">
			{#if error}
				{#each error as item}
					<Alert cssClass="variant-filled-error">
						<span class="block whitespace-pre-wrap break-words">{cutMessage(item)}</span>
					</Alert>
				{/each}
			{/if}
			{#if warnings}
				{#each warnings as item}
					<Alert cssClass="variant-filled-warning">
						<span class="block whitespace-pre-wrap break-words">{cutMessage(item)}</span>
					</Alert>
				{/each}
			{/if}
			{#if success}
			<div transition:fade={{ duration: 500 }}>
				<Alert cssClass="variant-filled-success" message={success} />
			</div>
			{/if}
			<div class="h-full w-full">
				{#if !wait}
					<slot {errorHandler} {successHandler} {warningHandler} {dateHandler}>render view</slot>
				{:else}
					<div class="flex gap-2 text-surface-600">
						<Fa icon={faLock} size="lg" />
						<span>This area is locked, because data is uploading</span>
					</div>
				{/if}
			</div>
		</div>
	</div>
{/if}
