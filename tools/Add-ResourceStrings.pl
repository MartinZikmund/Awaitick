#!/usr/bin/perl
# Adds strings to both Resources.resw files.
# Input (file argument or stdin): one "key<TAB>en-US text<TAB>cs-CZ text" per line; existing keys are updated.
use strict;
use warnings;
use utf8;
use FindBin;

my @rows;
binmode(STDIN, ':encoding(UTF-8)');
my $in = \*STDIN;
if (@ARGV) {
	open($in, '<:encoding(UTF-8)', $ARGV[0]) or die "Cannot read $ARGV[0]: $!";
}
while (my $line = <$in>) {
	$line =~ s/\r?\n$//;
	next if $line =~ /^\s*(#|$)/;
	my ($key, $en, $cs) = split(/\t/, $line, -1);
	die "Bad row: $line" unless defined $cs && length $key;
	push @rows, [$key, $en, $cs];
}

sub escape {
	my ($text) = @_;
	$text =~ s/&/&amp;/g;
	$text =~ s/</&lt;/g;
	$text =~ s/>/&gt;/g;
	return $text;
}

my @targets = (['en-US', 1], ['cs-CZ', 2]);
for my $target (@targets) {
	my ($culture, $column) = @$target;
	my $path = "$FindBin::Bin/../src/Awaitick/Strings/$culture/Resources.resw";
	open(my $fh, '<:raw:encoding(UTF-8)', $path) or die "Cannot read $path: $!";
	my $content = do { local $/; <$fh> };
	close($fh);
	my $eol = $content =~ /\r\n/ ? "\r\n" : "\n";

	for my $row (@rows) {
		my $key = $row->[0];
		my $value = escape($row->[$column]);
		my $entry = "  <data name=\"$key\" xml:space=\"preserve\">$eol    <value>$value</value>$eol  </data>$eol";
		if ($content !~ s/  <data name="\Q$key\E" xml:space="preserve">\r?\n    <value>.*?<\/value>\r?\n  <\/data>\r?\n/$entry/s) {
			$content =~ s/<\/root>/$entry<\/root>/ or die "No </root> in $path";
		}
	}

	open(my $out, '>:raw:encoding(UTF-8)', $path) or die "Cannot write $path: $!";
	print $out $content;
	close($out);
}
print scalar(@rows), " strings written\n";
