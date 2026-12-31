import { Injectable } from '@angular/core';
import type { jsPDF as JsPDFDocument } from 'jspdf';

export type ReportPdfValue = string | number;

export interface ReportPdfSection {
  title: string;
  columns: string[];
  rows: ReportPdfValue[][];
  rightAlignedColumns?: number[];
}

export interface PreparedReportPdf {
  context: string;
  sections: ReportPdfSection[];
}

@Injectable({ providedIn: 'root' })
export class ReportPdfService {
  async download(
    title: string,
    organizationName: string,
    context: string,
    sections: readonly ReportPdfSection[],
  ): Promise<void> {
    if (sections.length === 0) {
      throw new Error('No report data is available to export.');
    }

    const [{ jsPDF }, { default: autoTable }] = await Promise.all([
      import('jspdf'),
      import('jspdf-autotable'),
    ]);
    const document = new jsPDF({ orientation: 'landscape', unit: 'mm', format: 'a4' });
    const pageWidth = document.internal.pageSize.getWidth();
    const pageHeight = document.internal.pageSize.getHeight();
    const metadata = {
      title,
      organizationName,
      context,
      generatedAt: new Date().toLocaleString(),
    };

    document.setProperties({
      title: `${title} - ${organizationName}`,
      subject: context,
      author: 'Credora',
    });
    this.drawHeader(document, metadata, pageWidth);

    let cursorY = 41;
    for (const section of sections) {
      if (cursorY + 22 > pageHeight - 18) {
        document.addPage();
        cursorY = 41;
        this.drawHeader(document, metadata, pageWidth);
      }

      document.setTextColor(30, 49, 73);
      document.setFont('helvetica', 'bold');
      document.setFontSize(11);
      document.text(section.title, 14, cursorY);

      const columnStyles: Record<string, { halign: 'right' }> = {};
      for (const index of section.rightAlignedColumns ?? []) {
        columnStyles[String(index)] = { halign: 'right' };
      }

      autoTable(document, {
        startY: cursorY + 4,
        head: [section.columns],
        body: section.rows.map((row) => row.map((value) => String(value))),
        theme: 'grid',
        margin: { top: 41, right: 14, bottom: 16, left: 14 },
        styles: {
          font: 'helvetica',
          fontSize: 8,
          cellPadding: 2.2,
          overflow: 'linebreak',
          lineColor: [211, 219, 228],
          lineWidth: 0.15,
          textColor: [30, 41, 59],
        },
        headStyles: {
          fillColor: [24, 48, 78],
          textColor: [255, 255, 255],
          fontStyle: 'bold',
        },
        alternateRowStyles: { fillColor: [244, 247, 251] },
        columnStyles,
        rowPageBreak: 'avoid',
        willDrawPage: () => this.drawHeader(document, metadata, pageWidth),
      });

      const tableEnd = (document as JsPDFDocument & { lastAutoTable?: { finalY?: number } }).lastAutoTable?.finalY;
      cursorY = (tableEnd ?? cursorY + 8) + 9;
    }

    this.drawFooters(document, title, pageWidth, pageHeight);
    const browserWindow = globalThis.window;
    if (!browserWindow) {
      throw new Error('PDF downloads are only available in a browser.');
    }
    const fileName = `${this.fileSlug(title)}-${new Date().toISOString().slice(0, 10)}.pdf`;
    const downloadUrl = URL.createObjectURL(document.output('blob'));
    const link = globalThis.document.createElement('a');
    link.href = downloadUrl;
    link.download = fileName;
    link.hidden = true;
    globalThis.document.body.append(link);
    try {
      link.click();
    } finally {
      link.remove();
      browserWindow.setTimeout(() => URL.revokeObjectURL(downloadUrl), 60_000);
    }
  }

  private drawHeader(
    document: JsPDFDocument,
    metadata: { title: string; organizationName: string; context: string; generatedAt: string },
    pageWidth: number,
  ): void {
    document.setFillColor(24, 48, 78);
    document.rect(0, 0, pageWidth, 25, 'F');
    document.setTextColor(255, 255, 255);
    document.setFont('helvetica', 'bold');
    document.setFontSize(8);
    document.text('CREDORA', 14, 8);
    document.setFontSize(15);
    document.text(document.splitTextToSize(metadata.title, pageWidth - 95)[0], 14, 18);
    document.setFont('helvetica', 'normal');
    document.setFontSize(8);
    document.text(metadata.organizationName, pageWidth - 14, 10, { align: 'right' });
    document.text(`Generated ${metadata.generatedAt}`, pageWidth - 14, 17, { align: 'right' });

    document.setTextColor(71, 85, 105);
    document.setFontSize(8);
    const contextLines = document.splitTextToSize(metadata.context, pageWidth - 28).slice(0, 2);
    if (contextLines.length > 0) {
      document.text(contextLines, 14, 31, { lineHeightFactor: 1.1 });
    }
  }

  private drawFooters(document: JsPDFDocument, title: string, pageWidth: number, pageHeight: number): void {
    const pageCount = document.getNumberOfPages();
    for (let page = 1; page <= pageCount; page++) {
      document.setPage(page);
      document.setDrawColor(203, 213, 225);
      document.line(14, pageHeight - 12, pageWidth - 14, pageHeight - 12);
      document.setFont('helvetica', 'normal');
      document.setFontSize(7);
      document.setTextColor(100, 116, 139);
      document.text(`${title}  |  Generated by Credora`, 14, pageHeight - 7);
      document.text(`Page ${page} of ${pageCount}`, pageWidth - 14, pageHeight - 7, { align: 'right' });
    }
  }

  private fileSlug(title: string): string {
    return title.toLowerCase().normalize('NFKD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  }
}
