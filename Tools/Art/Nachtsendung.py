"""Compatibility entry for the second and third records on the four stations."""
import sys
from WerksradioMusik import render

if __name__ == '__main__':
    render(sys.argv[1:] or ('Sandwalzer', 'Allee', 'Kurbelzug', 'Luftfracht', 'Glaswind',
                            'Funkenflug', 'Flimmern', 'Nordlicht'))
