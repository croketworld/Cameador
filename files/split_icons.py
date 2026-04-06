import cv2
import numpy as np
import os

def split_icons(image_path, output_dir):
    # Obtener directorio del script
    script_dir = os.path.dirname(os.path.abspath(__file__))
    
    # Si la ruta no es absoluta, la hace relativa al script
    if not os.path.isabs(image_path):
        image_path = os.path.join(script_dir, image_path)
    
    # Cargar imagen
    img = cv2.imread(image_path)
    if img is None:
        print(f"ERROR: No se pudo cargar '{image_path}'")
        print(f"Directorio del script: {script_dir}")
        print(f"Directorio actual: {os.getcwd()}")
        return
    
    print(f"Imagen cargada: {img.shape[0]}x{img.shape[1]} px")
    
    # Crear directorio de salida (relativo al script)
    output_path = os.path.join(script_dir, output_dir)
    os.makedirs(output_path, exist_ok=True)

    # Preprocesamiento
    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    _, thresh = cv2.threshold(gray, 200, 255, cv2.THRESH_BINARY_INV)
    
    kernel = np.ones((3,3), np.uint8)
    dilation = cv2.dilate(thresh, kernel, iterations=2)
    erosion = cv2.erode(dilation, kernel, iterations=1)

    contours, _ = cv2.findContours(erosion, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    
    print(f"Contornos encontrados: {len(contours)}")

    count = 0
    for i, cnt in enumerate(contours):
        area = cv2.contourArea(cnt)
        x, y, w, h = cv2.boundingRect(cnt)
        
        if area > 500:
            roi = img[y:y+h, x:x+w]
            filename = os.path.join(output_path, f"icon_{count:03d}.png")
            cv2.imwrite(filename, roi)
            count += 1
            
    print(f"TOTAL: {count} iconos extraídos en '{output_path}'")

# Ejecutar
split_icons('AddIcon_00001_.png', 'output_icons')