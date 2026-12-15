<script>
	import { Accordion, AccordionItem } from '@skeletonlabs/skeleton';
	import { cutMessage } from '$lib/components/utils/messageUtils';

	export let title;
	export let count;
	export let messages;
	export let type;
</script>

<Accordion>
	<AccordionItem>
		<svelte:fragment slot="summary"><div class="font-bold justify-self-end">{count}&nbsp;{count === 1 ? (type === 'error' ? 'Error' : 'Warning') : (type === 'error' ? 'Errors' : 'Warnings')}</div></svelte:fragment>
		<svelte:fragment slot="lead"><div class="break-words whitespace-pre-wrap">{cutMessage(title)}</div></svelte:fragment>
		<svelte:fragment slot="content">
			<ol class="list-disc px-5 break-words w-11/12">
				{#each messages as m}
					<li class="break-words whitespace-pre-wrap">{cutMessage(m.replace(title + ":", ''))}</li>
				{/each}
			</ol>
		</svelte:fragment>
	</AccordionItem>
</Accordion>
