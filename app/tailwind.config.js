/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        primary: {
          50: '#f7ffe5',
          100: '#ecffc6',
          200: '#d9ff94',
          300: '#bfff56',
          400: '#a3ff1f',
          500: '#84ff00',
          600: '#65cc00',
          700: '#4d9900',
          800: '#3d7700',
          900: '#2d5900',
        },
        dark: {
          50: '#f5f5f5',
          100: '#e5e5e5',
          200: '#cccccc',
          300: '#b3b3b3',
          400: '#8c8c8c',
          500: '#666666',
          600: '#4d4d4d',
          700: '#333333',
          800: '#1a1a1a',
          900: '#0a0a0a',
        },
      },
    },
  },
  plugins: [],
}
