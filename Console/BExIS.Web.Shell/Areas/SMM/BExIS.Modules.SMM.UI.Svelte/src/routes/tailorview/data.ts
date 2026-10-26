import { writable } from 'svelte/store';
import { type SpeciesMatchingRow } from "$lib/types/types";


let rows: SpeciesMatchingRow[] = []

// shows all matching data
export let tailorEditStore = writable<SpeciesMatchingRow[]>(rows);

// shows only currently edited matching data
export let tailorOnlyEditsStore = writable<SpeciesMatchingRow[]>(rows);

export const cleanConfig = {
    sanitize_whitespaces: {
        apply: true,
        description: "Replace non-breaking spaces, zero-width spaces, tabs, and unusual Unicode spaces. Collapse multiple consecutive spaces into a single space.",
        label: "Sanitize whitespaces"
    },
    normalize_chars_and_dashes: {
        apply: true,
        description: "Normalize en-dashes, em-dashes, and non-breaking hyphens to standard ASCII hyphens. Standardize quotes and apostrophes if present.",
        label: "Normalize chars and dashes"
    },
    standardize_hybrids: {
        apply: true,
        description: "Infix hybrid: Genus x species or Genus X species or Genus ✕ species -> Genus × species. Prefix hybrid: x Genus species at start of string -> × Genus species.",
        label: "Standardize hybrids"
    },
    standardize_infraspecifics: {
        apply: true,
        description: "Matches exact rank keywords bounded by word boundaries to avoid mangling author initials.",
        label: "Standardize infraspecifics"
    },
    capitalize_genus: {
        apply: true,
        description: "Capitalize the first letter of the Genus (or the word right after a leading hybrid '×').",
        label: "Capitalize genus"
    },
    trim: {
        apply: true,
        description: "Trim double spaces into one.",
        label: "Trim"
    }
}

/**
 * Carefully cleans a scientific species name string while preserving author data.
 * Follows a conservative "do no harm" strategy: normalizes whitespace, dashes,
 * rank markers, and hybrid symbols without dropping any text or altering author capitalization.
 *
 * @param rawName - The raw species string (with or without author info, no commas).
 * @returns The safely cleaned canonical string.
 */
export function cleanName(rawName: string): string {
    if (!rawName) return '';

    let name = rawName;

    // --------------------------------------------------------------------------
    // 1. Whitespace & Control Character Sanitization
    // --------------------------------------------------------------------------
    if (cleanConfig.sanitize_whitespaces.apply) {
        name = name
        // Replace non-breaking spaces, zero-width spaces, tabs, and unusual Unicode spaces
        .replace(/[\u00A0\u1680\u2000-\u200A\u202F\u205F\u3000\uFEFF\t]/g, ' ')
        // Collapse multiple consecutive spaces into a single space
        .replace(/\s+/g, ' ')
        .trim();
    }

    if (!name) return '';

    // --------------------------------------------------------------------------
    // 2. Character & Dash Normalization
    // --------------------------------------------------------------------------
    if (cleanConfig.normalize_chars_and_dashes.apply) {
        name = name
        // Normalize en-dashes, em-dashes, and non-breaking hyphens to standard ASCII hyphens
        .replace(/[\u2010-\u2015]/g, '-')
        // Standardize quotes and apostrophes if present
        .replace(/[`'’‘]/g, "'");
    }

    // --------------------------------------------------------------------------
    // 3. Standardization of Hybrid Markers
    // --------------------------------------------------------------------------
    if (cleanConfig.standardize_hybrids.apply) {
        name = name
        // Infix hybrid: "Genus x species" or "Genus X species" or "Genus ✕ species" -> "Genus × species"
        .replace(/\s+[xX×✕✖]\s+/g, ' × ')
        // Prefix hybrid: "x Genus species" at start of string -> "× Genus species"
        .replace(/^[xX×✕✖]\s+/g, '× ');
    }

    // --------------------------------------------------------------------------
    // 4. Safe Standardization of Infraspecific Rank Indicators
    // --------------------------------------------------------------------------
    if (cleanConfig.standardize_infraspecifics.apply) {
        // Matches exact rank keywords bounded by word boundaries to avoid mangling author initials.
        name = name
        .replace(/\b(subsp|ssp|sub-sp)\.?\b/gi, 'subsp.')
        .replace(/\b(var)\.?\b/gi, 'var.')
        .replace(/\b(subvar)\.?\b/gi, 'subvar.')
        .replace(/\b(forma)\b/gi, 'f.');
    }

    // --------------------------------------------------------------------------
    // 5. Safe Genus Capitalization
    // --------------------------------------------------------------------------
    // Capitalize the first letter of the Genus (or the word right after a leading hybrid '×').
    if (cleanConfig.capitalize_genus.apply) {
        if (name.startsWith('× ')) {
            const rest = name.slice(2);
            name = '× ' + rest.charAt(0).toUpperCase() + rest.slice(1);
        } else {
            name = name.charAt(0).toUpperCase() + name.slice(1);
        }
    }

    // --------------------------------------------------------------------------
    // 6. Final Polish Trim
    // --------------------------------------------------------------------------
    if (cleanConfig.trim.apply) {
        return name.replace(/\s+/g, ' ').trim();
    } else {
        return name;
    }
}
