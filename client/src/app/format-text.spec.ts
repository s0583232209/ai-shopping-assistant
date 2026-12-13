// בדיקות ל-formatText: מודגש, רשימות, פסקאות, ** בלי סגירה, ו-HTML שנשאר טקסט (D-144).
import { formatText } from './format-text';

describe('formatText', () => {
  it('returns plain text as one paragraph with one segment', () => {
    expect(formatText('שלום')).toEqual([
      { kind: 'paragraph', lines: [{ kind: 'paragraph', segments: [{ text: 'שלום', bold: false }] }] },
    ]);
  });

  it('splits **bold** into segments', () => {
    const [block] = formatText('נעל **ריצה** קלה');

    expect(block.lines[0].segments).toEqual([
      { text: 'נעל ', bold: false },
      { text: 'ריצה', bold: true },
      { text: ' קלה', bold: false },
    ]);
  });

  it('groups consecutive "- " lines into one list', () => {
    const blocks = formatText('יש שתי אפשרויות:\n- **נעל א**: 279 ₪\n- נעל ב');

    expect(blocks.map((b) => b.kind)).toEqual(['paragraph', 'list']);
    expect(blocks[1].lines.length).toBe(2);
    expect(blocks[1].lines[0].segments[0]).toEqual({ text: 'נעל א', bold: true });
    expect(blocks[1].lines[1].segments).toEqual([{ text: 'נעל ב', bold: false }]);
  });

  it('splits paragraphs on empty lines and drops the empty lines', () => {
    const blocks = formatText('שורה א\n\n\nשורה ב');

    expect(blocks.length).toBe(2);
    expect(blocks[0].lines[0].segments[0].text).toBe('שורה א');
    expect(blocks[1].lines[0].segments[0].text).toBe('שורה ב');
  });

  it('keeps an unclosed ** as plain text', () => {
    const [block] = formatText('**סגור** ו**פתוח');

    expect(block.lines[0].segments).toEqual([
      { text: 'סגור', bold: true },
      { text: ' ו**פתוח', bold: false },
    ]);
  });

  it('keeps HTML as plain text in the segments', () => {
    const [block] = formatText('<script>alert(1)</script>');

    expect(block.lines[0].segments).toEqual([{ text: '<script>alert(1)</script>', bold: false }]);
  });

  it('returns no blocks for an empty text', () => {
    expect(formatText('')).toEqual([]);
  });
});
